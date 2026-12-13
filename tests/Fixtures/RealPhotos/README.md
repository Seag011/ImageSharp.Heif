# Реальные фотографии для тестов

Все пять файлов доступны офлайн вместе с исходниками тестов. Они **не входят в NuGet-пакеты**.
Лицензии фотографий: public domain / CC0; лицензия Unlicense на код не заменяет эти условия.
Имена, SHA-256, ссылки, происхождение и ожидаемые результаты записаны в `manifest.json`.

| Файл | Камера / исходная версия ПО | Размер | Содержимое и происхождение | Права |
| --- | --- | --- | --- | --- |
| `iphone-se-2020-ios26.heic` | iPhone SE (2nd generation), iOS 26.1 | 4032 × 3024 | Пейзаж Papamoa Hills; оригинальный HEIC камеры, байты не изменены | Public domain, Zade Viggers |
| `iphone8-cc0-derived.heic` | iPhone 8, iOS 11.3.1 | 1024 × 768 | Фотография цветовой мишени; конвертация CC0 DNG в HEIC | CC0, участник raw.pixls.us |
| `iphone12pro-cc0-derived.heic` | iPhone 12 Pro, iOS 14.3 | 768 × 1024 | Фотография озера; конвертация CC0 DNG в HEIC | CC0, участник raw.pixls.us |
| `nikon-z8-sdr.heif` | Nikon Z8 по описанию автора | 8256 × 5504 | Реальная фотография, обработанная в Lightroom; SDR, HEVC 10-bit | CC0, aaron-rust |
| `nikon-z8-hdr10.heic` | Nikon Z8 по описанию автора | 8256 × 5504 | Та же сцена в HDR, HEVC 10-bit | CC0, aaron-rust |

Два RAW-образца подтверждают работу с фотографиями разных iPhone, но **не доказывают
совместимость с оригинальным HEIC-энкодером iPhone 8 / 12 Pro**. Это явно отражено
в `cameraOriginal: false`, суффиксе `derived` и EXIF Software. Make/Model скопированы
из DNG, исходный Software записан отдельно в `sourceSoftware`.
Оригинальный iPhone HEIC в этой коллекции пока один. Образцов с неподтверждёнными
правами на распространение здесь нет.

SDR-файл Nikon только переименован из `.heic` в `.heif`; байты не изменены.
Это тот же HEIF-контейнер с HEVC, расширение файла не является отдельным кодеком.
У Nikon-файлов нет EXIF с моделью камеры: название камеры взято из описания автора,
а тест ожидает отсутствие EXIF. Не приписываем контейнеру отсутствующие метаданные.

## Источники и разрешения

- iPhone SE: [Mozilla Bugzilla, attachment 9534443](https://bugzilla.mozilla.org/attachment.cgi?id=9534443).
  [Заявление автора о public domain](https://bugzilla.mozilla.org/show_bug.cgi?id=2007323#c0)
  сохранено в `LICENSE-public-domain.txt`. Исходное имя: `2025_papamoa_hills_iOS.heic`.
- iPhone 8: [raw.pixls.us, запись 2835](https://raw.pixls.us/getfile.php/2835/nice/).
  iPhone 12 Pro: [запись 4264](https://raw.pixls.us/getfile.php/4264/nice/).
  [Каталог с лицензией каждой записи](https://raw.pixls.us/json/getrepository.php);
  извлечённые записи сохранены в `raw-pixls-provenance.json`.
  Обе записи явно помечены CC0; имя фотографа в них не указано.
- Nikon: [aaron-rust/hdr-sample-images](https://github.com/aaron-rust/hdr-sample-images),
  commit `df0d5df406ad0dbe2124d6f2a3700fe73dd3ead7`, каталог
  `different_file_formats_in_sdr_and_hdr`, файлы `3B_HEIC_SDR.heic` / `3A_HEIC_HDR.heic`.
  В README автор указывает Nikon Z8, обработку в Lightroom и CC0 для всех изображений.
- Текст CC0 — `LICENSE-CC0.txt`.

## Подготовка производных образцов и эталонов

Исходные DNG сверены с SHA-256 каталога; их хеши записаны в `sourceSha256`.
DNG не включены в проект. Конвертация выполнена один раз вне тестируемой .NET-библиотеки:

1. rawpy 0.28.0 / LibRaw 0.22.2: `postprocess(use_camera_wb=True, no_auto_bright=True,
   output_bps=8, output_color=rawpy.ColorSpace.sRGB)`; ориентацию применяет LibRaw.
2. Pillow 13.0.0: уменьшение до 1024 × 1024 с сохранением пропорций, LANCZOS.
   Добавлены sRGB ICC и Make/Model из исходного DNG; Software явно указывает конвертацию.
3. pillow-heif 1.9.0 / libheif 1.23.7 / x265 4.3: `quality=95`, `preset=medium`.
   В комплекте кодеков для автоматической установки также используется x265.

Эталонные RGBA-пиксели для всех пяти HEIF получены через pillow-heif 1.9.0,
libheif 1.23.7 и libde265 1.1.3, `convert_hdr_to_8bit=True`. Это отдельный путь
вызова API, **с тем же нативным декодером**, а не независимая реализация HEVC.
Берутся точки `floor(width * x), floor(height * y)` при долях
`(0.11, 0.12), (0.8, 0.15), (0.5, 0.5), (0.2, 0.85), (0.85, 0.9)`.
ICC не применяется к RGB, gain map не рендерится; допуск RGB — 4 из 255, alpha — точное сравнение.
Ожидаемые значения закреплены в manifest, а не вычисляются тестируемой библиотекой во время запуска.

## Что проверяется

- Unit: SHA-256 каждого файла, определение HEIF по заголовку, наличие ссылок на источник и лицензию.
- Integration: `Identify` и декодирование, размеры, primary frame, контрольные пиксели,
  EXIF Make/Model/Software, удаление Orientation, наличие/отсутствие ICC и EXIF.
- Для каждой фотографии: `TargetSize`, async encode/decode при `Quality=95`, сохранение
  метаданных и ICC, alpha, средняя абсолютная ошибка RGB не больше 6 из 255 по всему изображению.
- На оригинальном iPhone: `SkipMetadata` удаляет профили и не меняет пиксели.
- На том же фото сравниваются `Quality=0` и `Quality=100` по размеру и ошибке RGB.
  Во всех точках непрозрачной фотографии ожидается альфа 255 при обоих значениях.
  В ImageSharp 4 дополнительно проверяется обработка sRGB и Display P3 в режиме Compact.
- Package tests: чистый потребитель с одним `PackageReference` декодирует все три iPhone-образца
  после обычной сборки и RID publish, проверяет их SHA-256, размеры, EXIF/ICC и эталонные пиксели.
  Миниатюра оригинального HEIC проходит повторное кодирование через зарегистрированный
  энкодер при минимальном качестве с проверкой непрозрачности и метаданных.

SDR/HDR Nikon проверяют чтение 10-битного HEVC в поддерживаемый RGBA8.
Эти тесты **не обещают HDR tone mapping, gain-map rendering или сохранение 10-битной точности**.
Коллекция `Native` выполняется последовательно: полноразмерные Nikon имеют 45 Мп.
Все фотографии уже лежат в этом каталоге. Условия загрузки нативных кодеков описаны в [руководстве по тестам](../../../docs/ru/readme.test.md#кодеки-в-тестах).

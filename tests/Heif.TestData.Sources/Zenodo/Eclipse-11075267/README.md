# Eclipse · iPad mini (5th generation), iPhone SE (3rd generation)

В одном наборе есть снимки с iPad mini и iPhone SE. У обоих нечётные размеры или нестандартные пропорции и встроенный XMP. Сравните чтение широкого и обычного кадра.

**Объём** — 1,03 МБ. **Лицензия** — [CC-BY-4.0](LICENSE.txt).

Модель и версия взяты из полей `Model` и `Software`. Экспорт или обработка могли изменить метаданные.

## Тестовые данные

Размеры указаны после преобразований контейнера. Число бит относится к исходному изображению.

| Файл | Результат libheif | Особенности |
|---|---|---|
| [`iPad-mini-5th-generation-17.3.1.heic`](Samples/iPad-mini-5th-generation-17.3.1.heic) | 3119 × 712 · 8 бит · 4:2:0 | Сетка 7 × 2, плитки 512 × 512, ICC Display P3, XMP, EXIF Orientation 1. |
| [`iPhone-SE-3rd-generation-17.2.1.heic`](Samples/iPhone-SE-3rd-generation-17.2.1.heic) | 1992 × 1237 · 8 бит · 4:2:0 | Сетка 4 × 3, плитки 512 × 512, ICC Display P3, XMP, EXIF Orientation 1. |

[Манифест](manifest.json) содержит пути от корня этой папки, SHA-256 исходных и поставляемых файлов, параметры изображений и результаты проверки. Использовалась libheif 1.23.7. Поле `primaryDecoded` относится к основному изображению HEVC.

## Происхождение и условия использования

W0TBR April 2024 Eclipse WWV Doppler Shift

Авторы — Aardsma, Allen · W0TBR

[Zenodo](https://doi.org/10.5281/zenodo.11075267) · [CC-BY-4.0](https://creativecommons.org/licenses/by/4.0/)

При распространении сохраните авторство, ссылку на источник и лицензию, а также сведения об изменениях. Можно передавать этот README вместе с [LICENSE.txt](LICENSE.txt). Укажите дополнительные изменения, если внесёте их.

Файлы разложены по папкам и переименованы. Изображения не перекодировались. В таблице приведены ссылки на оригиналы у издателя.

| Образец | Имя у издателя | Изменения содержимого |
|---|---|---|
| [`iPad-mini-5th-generation-17.3.1.heic`](Samples/iPad-mini-5th-generation-17.3.1.heic) | [`W0TBR_04082024_07.heic`](https://zenodo.org/api/records/11075267/files/W0TBR_04082024_07.heic/content) | Байты совпадают. |
| [`iPhone-SE-3rd-generation-17.2.1.heic`](Samples/iPhone-SE-3rd-generation-17.2.1.heic) | [`W0TBR_04082024_02.heic`](https://zenodo.org/api/records/11075267/files/W0TBR_04082024_02.heic/content) | Удалены GPS-теги. Пиксели совпадают. |

В отмеченных файлах ExifTool 13.68 удалил GPS-теги. Контрольные суммы декодированных пикселей до и после обработки совпали. В исходных файлах по ссылкам координаты могут присутствовать.

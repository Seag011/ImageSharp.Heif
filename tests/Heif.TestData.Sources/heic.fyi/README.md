# heic.fyi

Синтетические таблицы и контрольные файлы. Удобная отправная точка для декодера HEVC. Серия из восьми ориентаций после применения преобразований даёт 1 200 × 800. Углы указаны против часовой стрелки. Проверяйте, что EXIF и преобразования контейнера не приводят к повторному повороту.

**Объём** — 10,29 МБ. **Лицензия** — [CC0-1.0](LICENSE.txt).

## Как запускать тесты

В каталоге `Samples/Core` находятся 22 обычных примера. Большую сетку `Large` удобно запускать отдельно. В `Detection` лежат HEIC с расширением JPG и последовательность HEICS. Для файлов из `Negative` успешное чтение в качестве HEVC не ожидается. JPEG и AVIF могут открыться в универсальном декодере.

**Несколько кадров.** В [burst](Samples/Core/multi-image-burst.heic) четыре верхнеуровневых изображения и явно заданный основной элемент. В [HEICS](Samples/Detection/image-sequence.heics) есть временная дорожка. Чтение основного изображения не проверяет проигрывание последовательности.

## Тестовые данные

Размеры указаны после преобразований контейнера. Число бит относится к исходному изображению.

| Файл | Результат libheif | Особенности |
|---|---|---|
| [`alpha-transparency.heic`](Samples/Core/alpha-transparency.heic) | 1200 × 1200 · 8 бит · 4:2:0 | Прозрачность от 0 до 255. Проверьте декодирование в RGBA. |
| [`basic-8bit-srgb.heic`](Samples/Core/basic-8bit-srgb.heic) | 1600 × 1200 · 8 бит · 4:2:0 | Базовый случай с цветовым пространством sRGB. |
| [`camera-style-10bit-422.hif`](Samples/Core/camera-style-10bit-422.hif) | 1600 × 1200 · 10 бит · 4:2:2 | Расширение .hif, марка heix, 10-битный цвет и 4:2:2. |
| [`chroma-420.heic`](Samples/Core/chroma-420.heic) | 1280 × 960 · 8 бит · 4:2:0 | Цветность с пониженной частотой по двум осям. Сравните с chroma-444. |
| [`chroma-444.heic`](Samples/Core/chroma-444.heic) | 1280 × 960 · 8 бит · 4:4:4 | Полное разрешение цветовых каналов. Сравните с chroma-420. |
| [`depth-map.heic`](Samples/Core/depth-map.heic) | 1200 × 900 · 8 бит · 4:2:0 | Дополнительная карта глубины 1 200 × 900. Не включайте её в число основных кадров. |
| [`display-p3-10bit.heic`](Samples/Core/display-p3-10bit.heic) | 1600 × 1200 · 10 бит · 4:2:0 | Встроенный профиль ICC Display P3 и глубина 10 бит. |
| [`exif-gps-date.heic`](Samples/Core/exif-gps-date.heic) | 1600 × 1200 · 8 бит · 4:2:0 | EXIF и XMP с датой и искусственными GPS-координатами. |
| [`generic-mif1-brand.heif`](Samples/Core/generic-mif1-brand.heif) | 1600 × 1200 · 8 бит · 4:2:0 | Основная марка mif1. Определение HEVC при расширении .heif. |
| [`greyscale-monochrome.heic`](Samples/Core/greyscale-monochrome.heic) | 1600 × 1200 · 8 бит · 4:0:0 | Один канал яркости. Проверьте отсутствие цветного оттенка при выводе в RGB. |
| [`grid-12mp-512px-tiles.heic`](Samples/Core/grid-12mp-512px-tiles.heic) | 4032 × 3024 · 8 бит · 4:2:0 | Сетка 8 × 6, 48 плиток по 512 × 512. Проверьте правую и нижнюю границы. |
| [`hdr-pq-10bit-bt2020.heic`](Samples/Core/hdr-pq-10bit-bt2020.heic) | 1600 × 1200 · 10 бит · 4:2:0 | HDR, BT.2020, передаточная функция PQ, свойства clli и mdcv. |
| [`multi-image-burst.heic`](Samples/Core/multi-image-burst.heic) | 1280 × 960 · 8 бит · 4:2:0 | Четыре самостоятельных изображения. Основное третье, индекс 2 при отсчёте с нуля. |
| [`orientation-1.heic`](Samples/Core/orientation-1.heic) | 1200 × 800 · 8 бит · 4:2:0 | EXIF 1, без преобразований. |
| [`orientation-2.heic`](Samples/Core/orientation-2.heic) | 1200 × 800 · 8 бит · 4:2:0 | EXIF 2, отражение слева направо. |
| [`orientation-3.heic`](Samples/Core/orientation-3.heic) | 1200 × 800 · 8 бит · 4:2:0 | EXIF 3, поворот на 180°. |
| [`orientation-4.heic`](Samples/Core/orientation-4.heic) | 1200 × 800 · 8 бит · 4:2:0 | EXIF 4, отражение сверху вниз. |
| [`orientation-5.heic`](Samples/Core/orientation-5.heic) | 1200 × 800 · 8 бит · 4:2:0 | EXIF 5, поворот на 270° и горизонтальное отражение. |
| [`orientation-6.heic`](Samples/Core/orientation-6.heic) | 1200 × 800 · 8 бит · 4:2:0 | EXIF 6, поворот на 270°. |
| [`orientation-7.heic`](Samples/Core/orientation-7.heic) | 1200 × 800 · 8 бит · 4:2:0 | EXIF 7, поворот на 270° и вертикальное отражение. |
| [`orientation-8.heic`](Samples/Core/orientation-8.heic) | 1200 × 800 · 8 бит · 4:2:0 | EXIF 8, поворот на 90°. |
| [`thumbnail-embedded.heic`](Samples/Core/thumbnail-embedded.heic) | 1600 × 1200 · 8 бит · 4:2:0 | Миниатюра 320 × 240. Для обычного чтения выбирайте основное изображение. |
| [`heic-with-jpg-extension.jpg`](Samples/Detection/heic-with-jpg-extension.jpg) | 1600 × 1200 · 8 бит · 4:2:0 | HEVC с расширением .jpg. Проверка определения HEIC по содержимому. |
| [`image-sequence.heics`](Samples/Detection/image-sequence.heics) | 640 × 480 · 8 бит · 4:2:0 | Дорожка HEVC из 24 кадров за 2 секунды. Проверяйте отдельно от чтения статической обложки. |
| [`large-48mp-grid.heic`](Samples/Large/large-48mp-grid.heic) | 8064 × 6048 · 8 бит · 4:2:0 | Сетка 16 × 12, 192 плитки. Проверка выделения памяти и обрезки краёв. |
| [`av1-image.avif`](Samples/Negative/av1-image.avif) | AVIF | Контейнер AVIF с кодеком AV1. Ожидается передача обработчику AVIF. |
| [`broken-ftyp.heic`](Samples/Negative/broken-ftyp.heic) | Отказ HEVC | Повреждённая марка ftyp. Проверьте отказ при распознавании HEIC. |
| [`broken-truncated.heic`](Samples/Negative/broken-truncated.heic) | Отказ HEVC | Обрезанные данные. Заголовок читается, полное декодирование должно завершиться ошибкой. |
| [`jpeg-with-heic-extension.heic`](Samples/Negative/jpeg-with-heic-extension.heic) | JPEG | JPEG с расширением .heic. Формат определяется по содержимому. |

[Манифест](manifest.json) содержит пути от корня этой папки, SHA-256 исходных и поставляемых файлов, параметры изображений и результаты проверки. Использовалась libheif 1.23.7. Поле `primaryDecoded` относится к основному изображению HEVC.

## Происхождение и условия использования

heic.fyi team samples

Авторы — heic.fyi team

[heic.fyi](https://heic.fyi/heic-sample-files) · [CC0-1.0](https://creativecommons.org/publicdomain/zero/1.0/)

Для материалов под CC0 указание автора добровольно. [Полный текст CC0](LICENSE.txt).

[Исходное уведомление издателя](NOTICE.txt) сохранено без изменений.

Имена файлов сохранены. Изменена только группировка по папкам. Байты всех 29 образцов совпадают с оригиналами. GPS в `exif-gps-date.heic` задан искусственно.

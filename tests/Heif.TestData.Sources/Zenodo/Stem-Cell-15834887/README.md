# Stem-Cell · iPhone SE (2nd generation)

iPhone SE (2nd generation). Проверьте сохранение EXIF и XMP и итоговый размер после сборки плиток.

**Объём** — 2,53 МБ. **Лицензия** — [CC-BY-4.0](LICENSE.txt).

Модель и версия взяты из полей `Model` и `Software`. Экспорт или обработка могли изменить метаданные.

## Тестовые данные

Размеры указаны после преобразований контейнера. Число бит относится к исходному изображению.

| Файл | Результат libheif | Особенности |
|---|---|---|
| [`iPhone-SE-2nd-generation-14.4.heic`](Samples/iPhone-SE-2nd-generation-14.4.heic) | 3024 × 4032 · 8 бит · 4:2:0 | Сетка 6 × 8, плитки 512 × 512, ICC Display P3, XMP, EXIF Orientation 1. |

[Манифест](manifest.json) содержит пути от корня этой папки, SHA-256 исходных и поставляемых файлов, параметры изображений и результаты проверки. Использовалась libheif 1.23.7. Поле `primaryDecoded` относится к основному изображению HEVC.

## Происхождение и условия использования

Source data File for Injury-Induced Intestinal Stem Cell Renewal Requires Capillary Morphogenesis Gene 2

Авторы — bracq, lucie

[Zenodo](https://doi.org/10.5281/zenodo.15834887) · [CC-BY-4.0](https://creativecommons.org/licenses/by/4.0/)

При распространении сохраните авторство, ссылку на источник и лицензию, а также сведения об изменениях. Можно передавать этот README вместе с [LICENSE.txt](LICENSE.txt). Укажите дополнительные изменения, если внесёте их.

Файлы разложены по папкам и переименованы. Изображения не перекодировались. В таблице приведены ссылки на оригиналы у издателя.

| Образец | Имя у издателя | Изменения содержимого |
|---|---|---|
| [`iPhone-SE-2nd-generation-14.4.heic`](Samples/iPhone-SE-2nd-generation-14.4.heic) | [`Fig2E_Macro images day3_02.heic`](https://zenodo.org/api/records/15834887/files/Fig2E_Macro%20images%20day3_02.heic/content) | Удалены GPS-теги. Пиксели совпадают. |

В отмеченных файлах ExifTool 13.68 удалил GPS-теги. Контрольные суммы декодированных пикселей до и после обработки совпали. В исходных файлах по ссылкам координаты могут присутствовать.

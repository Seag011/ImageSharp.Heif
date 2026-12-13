# Silk · iPhone 14

iPhone 14. Проверьте извлечение карты усиления HDR без изменения числа кадров. Основной кадр имеет глубину 8 бит.

**Объём** — 0,42 МБ. **Лицензия** — [CC-BY-4.0](LICENSE.txt).

Модель и версия взяты из полей `Model` и `Software`. Экспорт или обработка могли изменить метаданные.

## Тестовые данные

Размеры указаны после преобразований контейнера. Число бит относится к исходному изображению.

| Файл | Результат libheif | Особенности |
|---|---|---|
| [`iPhone-14-26.6.heic`](Samples/iPhone-14-26.6.heic) | 1744 × 1433 · 8 бит · 4:2:0 | Сетка 4 × 3, плитки 512 × 512, карта усиления HDR, ICC Display P3, XMP, EXIF Orientation 1. |

[Манифест](manifest.json) содержит пути от корня этой папки, SHA-256 исходных и поставляемых файлов, параметры изображений и результаты проверки. Использовалась libheif 1.23.7. Поле `primaryDecoded` относится к основному изображению HEVC.

## Происхождение и условия использования

Silk manufacture and application using laboratory sericulture of the Bombyx mori Escarlata strain

Авторы — Brady, Daniel Joseph · Wing Si Lai, Franziska · Kirubakaran, Srinithi · Urban, Maximilian · Fischer, Manuel · Steiniger, Frank · Thamm, Jana · Seib, Philipp

[Zenodo](https://doi.org/10.5281/zenodo.24133372) · [CC-BY-4.0](https://creativecommons.org/licenses/by/4.0/)

При распространении сохраните авторство, ссылку на источник и лицензию, а также сведения об изменениях. Можно передавать этот README вместе с [LICENSE.txt](LICENSE.txt). Укажите дополнительные изменения, если внесёте их.

Файлы разложены по папкам и переименованы. Изображения не перекодировались. В таблице приведены ссылки на оригиналы у издателя.

| Образец | Имя у издателя | Изменения содержимого |
|---|---|---|
| [`iPhone-14-26.6.heic`](Samples/iPhone-14-26.6.heic) | [`Silk nanoparticle suspensions Siblings #1 and #2.HEIC`](https://zenodo.org/api/records/24133372/files/Silk%20nanoparticle%20suspensions%20Siblings%20%231%20and%20%232.HEIC/content) | Удалены GPS-теги. Пиксели совпадают. |

В отмеченных файлах ExifTool 13.68 удалил GPS-теги. Контрольные суммы декодированных пикселей до и после обработки совпали. В исходных файлах по ссылкам координаты могут присутствовать.

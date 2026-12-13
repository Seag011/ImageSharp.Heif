# Mendeley-Data

Снимки листьев с iPhone 7 Plus и 8 Plus. У обоих Orientation равен 6. У первого поворот задан в контейнере, у второго отсутствует irot. Сравните размеры до и после автоматической ориентации по EXIF.

**Объём** — 2,54 МБ. **Лицензия** — [CC-BY-4.0](LICENSE.txt).

Модель и версия взяты из полей `Model` и `Software`. Экспорт или обработка могли изменить метаданные.

## Тестовые данные

Размеры указаны после преобразований контейнера. Число бит относится к исходному изображению.

| Файл | Результат libheif | Особенности |
|---|---|---|
| [`iPhone-7-Plus-15.7.9.heic`](Samples/iPhone-7-Plus-15.7.9.heic) | 3024 × 4032 · 8 бит · 4:2:0 | Сетка 6 × 8, плитки 512 × 512, ICC Display P3, миниатюра, EXIF Orientation 6, поворот 270° против часовой стрелки. |
| [`iPhone-8-Plus-16.7.11.heic`](Samples/iPhone-8-Plus-16.7.11.heic) | 4032 × 3024 · 8 бит · 4:2:0 | Сетка 8 × 6, плитки 512 × 512, ICC Display P3, миниатюра, EXIF Orientation 6, нет irot. |

[Манифест](manifest.json) содержит пути от корня этой папки, SHA-256 исходных и поставляемых файлов, параметры изображений и результаты проверки. Использовалась libheif 1.23.7. Поле `primaryDecoded` относится к основному изображению HEVC.

## Происхождение и условия использования

Kurdistan Watermelon Disease Classification Image Dataset (Halabja, Penjwin, and Sharazur)

Авторы — Hiwa Omer Hassan · Rawaz Mansur Salih · Kaziwa Hawre Mohammed · Aram Omer Mohammed

[Mendeley Data](https://doi.org/10.17632/4dyy62bvfp.1) · [CC-BY-4.0](https://creativecommons.org/licenses/by/4.0/)

При распространении сохраните авторство, ссылку на источник и лицензию, а также сведения об изменениях. Можно передавать этот README вместе с [LICENSE.txt](LICENSE.txt). Укажите дополнительные изменения, если внесёте их.

Файлы разложены по папкам и переименованы. Изображения не перекодировались. В таблице приведены ссылки на оригиналы у издателя.

| Образец | Имя у издателя | Изменения содержимого |
|---|---|---|
| [`iPhone-7-Plus-15.7.9.heic`](Samples/iPhone-7-Plus-15.7.9.heic) | [`2025_07_10_10_07_IMG_7439.HEIC`](https://data.mendeley.com/public-files/datasets/4dyy62bvfp/files/847b3021-b309-44fa-b3be-9b691c8a06e3/file_downloaded) | Удалены GPS-теги. Пиксели совпадают. |
| [`iPhone-8-Plus-16.7.11.heic`](Samples/iPhone-8-Plus-16.7.11.heic) | [`2025_07_09_18_51_IMG_7435.HEIC`](https://data.mendeley.com/public-files/datasets/4dyy62bvfp/files/ff832240-087c-493c-9ecc-cc2f6ca2164f/file_downloaded) | Удалены GPS-теги. Пиксели совпадают. |

В отмеченных файлах ExifTool 13.68 удалил GPS-теги. Контрольные суммы декодированных пикселей до и после обработки совпали. В исходных файлах по ссылкам координаты могут присутствовать.

# AeEggCounter-Training · iPhone 12 Pro Max, iPhone 15 Pro Max

Широкие панорамы с iPhone 12 Pro Max и 15 Pro Max. У двух файлов iPhone 12 Pro Max с iOS 16.0.2 разные наборы каналов. Один содержит альфа-канал. Максимальная ширина составляет 13 940 пикселей. В профиле starter используются три файла. Отказ из папки Limits проверяйте отдельно от семи корректных изображений.

**Объём** — 24,32 МБ. **Лицензия** — [CC0-1.0](LICENSE.txt).

Модель и версия взяты из полей `Model` и `Software`. Экспорт или обработка могли изменить метаданные.

## Тестовые данные

Размеры указаны после преобразований контейнера. Число бит относится к исходному изображению.

| Файл | Результат libheif | Особенности |
|---|---|---|
| [`item-count-1026.heic`](Samples/Limits/item-count-1026.heic) · `starter` | Лимит libheif | 1 026 элементов в iinf. При лимите 1 000 libheif 1.23.7 возвращает ошибку ограничения. |
| [`iPhone-12-Pro-Max-16.0.2-alpha.heic`](Samples/iPhone-12-Pro-Max-16.0.2-alpha.heic) · `starter` | 9314 × 3914 · 8 бит · 4:2:0 | RGBA с альфой от 0 до 255, NCLX, XMP, EXIF Orientation 1. |
| [`iPhone-12-Pro-Max-16.0.2.heic`](Samples/iPhone-12-Pro-Max-16.0.2.heic) | 6286 × 1674 · 8 бит · 4:2:0 | Сетка 25 × 14, плитки 256 × 128, ICC Display P3, XMP, EXIF Orientation 1. |
| [`iPhone-15-Pro-Max-17.0.3.heic`](Samples/iPhone-15-Pro-Max-17.0.3.heic) · `starter` | 7460 × 2172 · 8 бит · 4:2:0 | Сетка 30 × 17, плитки 256 × 128, ICC Display P3, XMP, EXIF Orientation 1. |
| [`iPhone-15-Pro-Max-17.1.1.heic`](Samples/iPhone-15-Pro-Max-17.1.1.heic) | 12154 × 3836 · 8 бит · 4:2:0 | Сетка 12 × 30, плитки 1024 × 128, ICC Display P3, XMP, EXIF Orientation 1. |
| [`iPhone-15-Pro-Max-17.2.1.heic`](Samples/iPhone-15-Pro-Max-17.2.1.heic) | 11694 × 3890 · 8 бит · 4:2:0 | Сетка 12 × 31, плитки 1024 × 128, NCLX, XMP, EXIF Orientation 1. |
| [`iPhone-15-Pro-Max-17.4.1.heic`](Samples/iPhone-15-Pro-Max-17.4.1.heic) | 12968 × 3894 · 8 бит · 4:2:0 | Сетка 13 × 31, плитки 1024 × 128, ICC Display P3, XMP, EXIF Orientation 1. |
| [`iPhone-15-Pro-Max-17.5.heic`](Samples/iPhone-15-Pro-Max-17.5.heic) | 13940 × 3872 · 8 бит · 4:2:0 | Сетка 14 × 31, плитки 1024 × 128, ICC Display P3, XMP, EXIF Orientation 1. |

[Манифест](manifest.json) содержит пути от корня этой папки, SHA-256 исходных и поставляемых файлов, параметры изображений и результаты проверки. Использовалась libheif 1.23.7. Поле `primaryDecoded` относится к основному изображению HEVC.

## Происхождение и условия использования

AeEggCounter development: Training sample image dataset - Unmarked and marked images

Авторы — Costa-da-Silva Andre Luis · Zhou, Jun · Palacios, Roberto Carlos · Fernandez, Claudia Ramirez · Gonzalez, Melissa · Pravia, Dylan · Miao, Lawrence · Adam Frederiksen · Gunter, Sarah · DeGennaro, Matthew · Nolan, Melissa

[Harvard Dataverse](https://doi.org/10.7910/DVN/9CWR4C) · [CC0-1.0](https://creativecommons.org/publicdomain/zero/1.0/)

Для материалов под CC0 указание автора добровольно. [Полный текст CC0](LICENSE.txt).

Файлы разложены по папкам и переименованы. Изображения не перекодировались. В таблице приведены ссылки на оригиналы у издателя.

| Образец | Имя у издателя | Изменения содержимого |
|---|---|---|
| [`item-count-1026.heic`](Samples/Limits/item-count-1026.heic) | [`field_2023_141_week 27_4eggs_Marked.HEIC`](https://dataverse.harvard.edu/api/access/datafile/12128791) | Байты совпадают. |
| [`iPhone-12-Pro-Max-16.0.2-alpha.heic`](Samples/iPhone-12-Pro-Max-16.0.2-alpha.heic) | [`field_2023_160_week 36_37eggs_Marked.HEIC`](https://dataverse.harvard.edu/api/access/datafile/12128811) | Байты совпадают. |
| [`iPhone-12-Pro-Max-16.0.2.heic`](Samples/iPhone-12-Pro-Max-16.0.2.heic) | [`field_2023_103_week 32_3eggs_Marked.heic`](https://dataverse.harvard.edu/api/access/datafile/12129075) | Байты совпадают. |
| [`iPhone-15-Pro-Max-17.0.3.heic`](Samples/iPhone-15-Pro-Max-17.0.3.heic) | [`field_2023_157_week 41.heic`](https://dataverse.harvard.edu/api/access/datafile/12128997) | Байты совпадают. |
| [`iPhone-15-Pro-Max-17.1.1.heic`](Samples/iPhone-15-Pro-Max-17.1.1.heic) | [`field_2023_159_week 47_2eggs_Marked.HEIC`](https://dataverse.harvard.edu/api/access/datafile/12128901) | Байты совпадают. |
| [`iPhone-15-Pro-Max-17.2.1.heic`](Samples/iPhone-15-Pro-Max-17.2.1.heic) | [`field_2024_111_week 3_36 eggs_Marked.HEIC`](https://dataverse.harvard.edu/api/access/datafile/12129041) | Байты совпадают. |
| [`iPhone-15-Pro-Max-17.4.1.heic`](Samples/iPhone-15-Pro-Max-17.4.1.heic) | [`field_2024_154_week 18_1 egg_Marked.HEIC`](https://dataverse.harvard.edu/api/access/datafile/12129071) | Байты совпадают. |
| [`iPhone-15-Pro-Max-17.5.heic`](Samples/iPhone-15-Pro-Max-17.5.heic) | [`field_2024_140_week 21_33 eggs_Marked.HEIC`](https://dataverse.harvard.edu/api/access/datafile/12128776) | Байты совпадают. |

# Laser-Synthesis · iPhone 11

Два снимка iPhone 11 с разными значениями Software. Совпадают размеры кадра и схема плиток. Можно сравнивать структуру контейнера и чтение миниатюр.

**Объём** — 1,58 МБ. **Лицензия** — [CC-BY-4.0](LICENSE.txt).

Модель и версия взяты из полей `Model` и `Software`. Экспорт или обработка могли изменить метаданные.

## Тестовые данные

Размеры указаны после преобразований контейнера. Число бит относится к исходному изображению.

| Файл | Результат libheif | Особенности |
|---|---|---|
| [`iPhone-11-16.0.heic`](Samples/iPhone-11-16.0.heic) | 4032 × 3024 · 8 бит · 4:2:0 | Сетка 8 × 6, плитки 512 × 512, ICC Display P3, миниатюра, EXIF Orientation 1. |
| [`iPhone-11-17.0.heic`](Samples/iPhone-11-17.0.heic) | 4032 × 3024 · 8 бит · 4:2:0 | Сетка 8 × 6, плитки 512 × 512, ICC Display P3, миниатюра, EXIF Orientation 1. |

[Манифест](manifest.json) содержит пути от корня этой папки, SHA-256 исходных и поставляемых файлов, параметры изображений и результаты проверки. Использовалась libheif 1.23.7. Поле `primaryDecoded` относится к основному изображению HEVC.

## Происхождение и условия использования

Original and Raw Images for "A Review on Pulsed Laser-Based Synthesis of Carbon and Graphene Quantum Dots in Liquids: From Fundamentals, Chemistry to Bio Applications and Beyond"

Авторы — Cortes, Francis Rey · Falomir, Eva · Doñate-Buendía, Carlos · Mínguez-Vega, Gladys

[Zenodo](https://doi.org/10.5281/zenodo.21340299) · [CC-BY-4.0](https://creativecommons.org/licenses/by/4.0/)

© 2025 The Authors

При распространении сохраните авторство, ссылку на источник и лицензию, а также сведения об изменениях. Можно передавать этот README вместе с [LICENSE.txt](LICENSE.txt). Укажите дополнительные изменения, если внесёте их.

Файлы разложены по папкам и переименованы. Изображения не перекодировались. В таблице приведены ссылки на оригиналы у издателя.

| Образец | Имя у издателя | Изменения содержимого |
|---|---|---|
| [`iPhone-11-16.0.heic`](Samples/iPhone-11-16.0.heic) | [`IMG_2986.HEIC`](https://zenodo.org/api/records/21340299/files/IMG_2986.HEIC/content) | Удалены GPS-теги. Пиксели совпадают. |
| [`iPhone-11-17.0.heic`](Samples/iPhone-11-17.0.heic) | [`CQDs_at_diff_solvents.HEIC`](https://zenodo.org/api/records/21340299/files/CQDs_at_diff_solvents.HEIC/content) | Удалены GPS-теги. Пиксели совпадают. |

В отмеченных файлах ExifTool 13.68 удалил GPS-теги. Контрольные суммы декодированных пикселей до и после обработки совпали. В исходных файлах по ссылкам координаты могут присутствовать.

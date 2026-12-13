# Тестовые данные HEIF и HEIC

89 образцов из 47 исходных коллекций. Каждый проект можно скопировать отдельно. В его папке лежат образцы, описание ожидаемого результата, полный текст лицензии и локальный манифест. Все файлы доступны без загрузки из сети.

| Площадка | Проектов | Файлов | Лицензия | Что проверять |
|---|---:|---:|---|---|
| [heic.fyi](heic.fyi/README.md) | 1 | 29 | CC0 | Ориентации 1–8, HDR, прозрачность, глубина, серия и последовательность, ошибки формата |
| [HEIC.Best](heic.best/README.md) | 1 | 1 | CC0 | Обрезка по clap до 320 × 427 |
| [Harvard Dataverse](Harvard-Dataverse/README.md) | 6 | 13 | CC0 | Снимки iPhone, панорамы до 13 940 пикселей по ширине, альфа-канал, ограничение числа элементов |
| [Mendeley Data](Mendeley-Data/README.md) | 1 | 2 | CC BY 4.0 | iPhone 7 Plus и 8 Plus, различия EXIF и irot |
| [Zenodo](Zenodo/README.md) | 38 | 44 | CC BY 4.0 | iPhone, iPad, Samsung, HDR, портретные маски, 10-битный HEVC |

## С чего начать

Для короткого прогона возьмите [heic.fyi](heic.fyi/README.md) и три образца из [AeEggCounter Training](Harvard-Dataverse/AeEggCounter-Training-9CWR4C/README.md). Профиль `starter` в [манифесте](manifest.json) объединяет эти 32 файла под CC0, всего 17,4 МБ. Профиль `cc0` охватывает все 43 файла под CC0. Для проверки конкретных устройств профиль `iphone` выбирает по одному снимку на каждую из 26 моделей.

Для обычной проверки декодера выбирайте `kind = hevc` (83 файла). Один из них имеет расширение JPG. Отдельно проверяйте `sequence`, два повреждённых файла, JPEG, AVIF и случай превышения лимита. Все пути в манифестах отсчитываются от папки соответствующего манифеста.

## Публикация

[Условия использования](LICENSE.md) и [сведения об авторах](ATTRIBUTION.md) относятся к конкретным коллекциям. При переносе отдельного проекта оставьте в папке README и LICENSE.txt, а также NOTICE.txt, если он есть. В каждом локальном README указаны изменения.

[Отчёт с поиском](Reports/HEIF-Coverage.html) · [Результаты проверки 1 305 записей](Reports/audit.csv) · [Контрольные суммы](SHA256SUMS)

<details>
<summary>Все 47 проектов и их особенности</summary>

| Проект | Устройство или тип | Особенности |
|---|---|---|
| [heic.fyi](heic.fyi/README.md) | Тестовые таблицы | Технические тесты и ошибки |
| [heic.best](heic.best/README.md) | HEIC с clap | Нечётная высота |
| [AeEggCounter-Testing-TL5NP2](Harvard-Dataverse/AeEggCounter-Testing-TL5NP2/README.md) | iPhone 16 Pro Max | нечётный размер, XMP, ICC |
| [AeEggCounter-Training-9CWR4C](Harvard-Dataverse/AeEggCounter-Training-9CWR4C/README.md) | iPhone 12 Pro Max, iPhone 15 Pro Max | 1 026 элементов при лимите 1 000, альфа, 48 Мп и более |
| [Biochar-U5YLH5](Harvard-Dataverse/Biochar-U5YLH5/README.md) | iPhone 14 Pro | карта HDR |
| [BrxC-Gels-SMUULI](Harvard-Dataverse/BrxC-Gels-SMUULI/README.md) | iPhone XR | нечётный размер, XMP, ICC |
| [Grain-Properties-31KT36](Harvard-Dataverse/Grain-Properties-31KT36/README.md) | iPhone X | миниатюра, ICC |
| [Sugarcane-CSJQLR](Harvard-Dataverse/Sugarcane-CSJQLR/README.md) | iPhone 11 | нечётный размер, XMP, ICC |
| [Mendeley-Data](Mendeley-Data/README.md) | iPhone 7 Plus, iPhone 8 Plus | EXIF с irot и без irot |
| [BioImage-16993297](Zenodo/BioImage-16993297/README.md) | iPhone 12 | XMP, ICC |
| [Bivalves-17195716](Zenodo/Bivalves-17195716/README.md) | iPhone 11 Pro | миниатюра, ICC, поворот |
| [Butterfly-14227327](Zenodo/Butterfly-14227327/README.md) | iPhone 14 Pro | карта HDR |
| [Carbonate-14541699](Zenodo/Carbonate-14541699/README.md) | iPhone 11 | миниатюра, ICC |
| [Contagion-7730459](Zenodo/Contagion-7730459/README.md) | iPhone 11 | миниатюра, ICC, поворот |
| [DATS-4323494](Zenodo/DATS-4323494/README.md) | iPhone 12 Pro | карта HDR |
| [Diatoms-22284596](Zenodo/Diatoms-22284596/README.md) | iPhone 12 | карта HDR |
| [Eclipse-11075267](Zenodo/Eclipse-11075267/README.md) | iPad mini (5th generation), iPhone SE (3rd generation) | нечётный размер, XMP, ICC |
| [Elastomers-19217336](Zenodo/Elastomers-19217336/README.md) | iPhone 12 mini | карта HDR |
| [Elderly-Vision-21402392](Zenodo/Elderly-Vision-21402392/README.md) | iPhone 13 Pro | карта HDR |
| [FRB-18518548](Zenodo/FRB-18518548/README.md) | Galaxy S24 Ultra | карта HDR |
| [Farmers-Shield-12191078](Zenodo/Farmers-Shield-12191078/README.md) | SM-E236B | миниатюра, поворот |
| [Fieldnotes-17765342](Zenodo/Fieldnotes-17765342/README.md) | iPhone 13 Pro Max | карта HDR |
| [Forest-23219291](Zenodo/Forest-23219291/README.md) | iPhone 15 | карта HDR |
| [Golf-5519493](Zenodo/Golf-5519493/README.md) | iPhone 7 Plus | миниатюра, ICC, поворот |
| [Governance-23288215](Zenodo/Governance-23288215/README.md) | iPhone 17 Pro Max | стили Apple, карта HDR, 48 Мп и более |
| [Ikat-12050594](Zenodo/Ikat-12050594/README.md) | iPhone 12 mini | карта HDR |
| [Interior-16595027](Zenodo/Interior-16595027/README.md) | iPhone 14 Pro Max | карта HDR |
| [Jupiter-15191509](Zenodo/Jupiter-15191509/README.md) | iPhone 14 Pro Max | карта HDR |
| [Kale-24722544](Zenodo/Kale-24722544/README.md) | iPhone 17 Pro Max | карта HDR |
| [Laser-Synthesis-21340299](Zenodo/Laser-Synthesis-21340299/README.md) | iPhone 11 | миниатюра, ICC |
| [Leishmaniasis-22234772](Zenodo/Leishmaniasis-22234772/README.md) | SM-A536E | миниатюра |
| [Macrocheles-13312836](Zenodo/Macrocheles-13312836/README.md) | iPhone 13 Pro Max | карта HDR |
| [Mens-Health-17727958](Zenodo/Mens-Health-17727958/README.md) | iPhone 13 | карта HDR |
| [Microfluidics-20145756](Zenodo/Microfluidics-20145756/README.md) | iPad Pro 13-inch (M5) | миниатюра, ICC |
| [NHMA-10731089](Zenodo/NHMA-10731089/README.md) | iPhone 8 Plus | миниатюра, ICC |
| [Northern-Virginia-24352528](Zenodo/Northern-Virginia-24352528/README.md) | iPhone 18 Pro Max | стили Apple, карта HDR |
| [Oviedo-19495918](Zenodo/Oviedo-19495918/README.md) | HEVC 10 бит | 4:2:0 и 4:4:4 |
| [Particles-21940871](Zenodo/Particles-21940871/README.md) | iPhone 12 Pro | карта HDR |
| [Prosser-17114909](Zenodo/Prosser-17114909/README.md) | iPhone 16 | глубина, стили Apple, карта HDR |
| [Pumice-17129401](Zenodo/Pumice-17129401/README.md) | iPhone 12 Pro | карта HDR |
| [Resonance-22046636](Zenodo/Resonance-22046636/README.md) | iPhone Air | стили Apple, карта HDR |
| [Ricehusk-19590418](Zenodo/Ricehusk-19590418/README.md) | SM-A127F | 48 Мп и более |
| [Siafi-24745505](Zenodo/Siafi-24745505/README.md) | iPhone 16e | карта HDR |
| [Silk-24133372](Zenodo/Silk-24133372/README.md) | iPhone 14 | карта HDR |
| [Skopou-20793576](Zenodo/Skopou-20793576/README.md) | iPhone 14 | карта HDR |
| [Stem-Cell-15834887](Zenodo/Stem-Cell-15834887/README.md) | iPhone SE (2nd generation) | XMP, ICC |
| [Temple-19468980](Zenodo/Temple-19468980/README.md) | Galaxy A16 5G | поворот |

</details>

# Third-party notices · Сторонние компоненты

[English README](README.md) · [Русский README](https://github.com/Seag011/ImageSharp.Heif/blob/HEAD/README.ru.md) · [Disclaimer / Отказ от ответственности](DISCLAIMER.md)

## Component licenses · Лицензии компонентов

| Component / Компонент | Version / Версия | Terms for this project / Условия для проекта |
| --- | --- | --- |
| ImageSharp.Heif, ImageSharp.Heif.Tools, scripts and original documentation / Собственный код, скрипты и документация | 3.x, 4.x, Tool 1.x / 2.x | [The Unlicense](LICENSE) |
| [SixLabors.ImageSharp](https://github.com/SixLabors/ImageSharp/blob/main/LICENSE) | `[X.Y.Z, 4.0.0)` (V3), `[X.Y.Z, 5.0.0)` (V4). X.Y.Z = compile target / версия компиляции | [Apache-2.0](https://www.apache.org/licenses/LICENSE-2.0) for this open-source project / для этого открытого проекта |
| [libheif](https://github.com/strukturag/libheif) | 1.23.7 | LGPL-3.0-or-later |
| [libde265](https://github.com/strukturag/libde265) | 1.1.3 | LGPL-3.0-or-later |
| [Kvazaar](https://github.com/ultravideo/kvazaar) | Test sample generation / Создание тестовых файлов | BSD-3-Clause |
| [x265](https://www.videolan.org/developers/x265.html) | 4.3 | [GPLv2](https://spdx.org/licenses/GPL-2.0-only.html) in the downloaded wheel / в загружаемом архиве |
| [Pillow-HEIF](https://pypi.org/project/pillow-heif/1.9.0/) | 1.9.0 | Source / исходники BSD-3-Clause, binary wheels / готовые архивы GPLv2 |
| [MinGW-w64](https://sourceforge.net/p/mingw-w64/mingw-w64/ci/master/tree/COPYING) | Windows DLLs | libgcc, libstdc++ — GPLv3 with [GCC Runtime Library Exception](https://www.gnu.org/licenses/gcc-exception-3.1.html), libwinpthread — MIT, BSD |
| [xUnit.net v3](https://github.com/xunit/xunit), [Microsoft.Testing.Platform](https://github.com/microsoft/testfx) | 4.0.4, 2.5.3 | Apache-2.0, MIT · Tests only / Только для тестов |

## English

**ImageSharp.** This open-source project uses ImageSharp under [Apache 2.0](https://www.apache.org/licenses/LICENSE-2.0) under section 2 of the terms supplied with the referenced packages. NuGet resolves the assembly separately. The tool has no ImageSharp dependency. Keep the [Six Labors build key](https://licensing.sixlabors.com/) private. Check the terms for the version resolved by your own application and preserve applicable notices if you redistribute its assembly.

**External codecs.** The source archive and NuGet packages contain no native binaries or wheels. When building an application with `HeifAutoInstall=true`, the tool retrieves the official PyPI wheel if downloads are allowed and no verified local source is available. It extracts the libraries listed in `src/ImageSharp.Heif.Tools/runtimes.json` and copies them into the application's build and publish outputs. No Python modules are installed. For a manually supplied build or system packages, verify that provider's versions and terms separately.

**Redistributing applications.** The wheel publisher identifies its binary wheels as GPLv2 in `LICENSES_bundled.txt`. That file and `LICENSE.pillow-heif.txt` travel with the extracted libraries. When distributing an application, a container or a shared cache, assess the scope of the GPL and LGPL, required license texts, corresponding source and the ability to replace or relink the libraries. Verify the exact build sources and scripts for the binaries you distribute. The tool does not supply them. If you cannot meet the applicable terms, supply a suitable runtime via `HeifNativeDirectory`. Upstream projects include [libheif](https://github.com/strukturag/libheif/tree/v1.23.7), [libde265](https://github.com/strukturag/libde265/tree/v1.1.3) and [x265](https://github.com/Multicorewareinc/x265/tree/4.3).

**Test materials.** The project's photo sets are excluded from NuGet. In the source tree, keep `tests/Heif.TestData.Sources/LICENSE.md`, `ATTRIBUTION.md`, manifests and per-source records with the 43 [CC0](https://creativecommons.org/publicdomain/zero/1.0/) and 46 [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) samples. For CC BY, credit the creators, link the source and license, retain notices, identify changes and avoid additional restrictions. No endorsement is implied. See `tests/Fixtures/README.md` and `tests/Fixtures/RealPhotos/README.md` for the separate libheif files, locally generated fixtures, public-domain dedication and CC0 photos. Respect privacy and third-party rights when using the images.

**HEVC.** The Unlicense does not grant third-party patent rights. Assess the intended use and distribution territories separately. See the [HEVC Advance FAQ](https://accessadvance.com/faq/).

## Русский

**ImageSharp.** Для этого открытого проекта применяется [Apache 2.0](https://www.apache.org/licenses/LICENSE-2.0) по разделу 2 условий используемых версий ImageSharp. Сборку библиотеки NuGet получает отдельно. У Tool нет зависимости от ImageSharp. Храните [ключ Six Labors](https://licensing.sixlabors.com/) вне публичного доступа. Проверьте условия версии, используемой вашим приложением, и сохраните необходимые уведомления при распространении сборки.

**Внешние кодеки.** В архиве проекта и пакетах NuGet нет нативных библиотек или архивов wheel. При сборке приложения с `HeifAutoInstall=true` утилита получает архив с PyPI для целевой платформы, если нет локального источника и разрешена загрузка. Он извлекает библиотеки из списка `src/ImageSharp.Heif.Tools/runtimes.json` и копирует их в выходной каталог приложения. Модули Python не устанавливаются. Если вы предоставляете свои библиотеки или используете системные пакеты, проверьте версии и условия своего поставщика.

**Распространение приложений.** В `LICENSES_bundled.txt` поставщик указывает GPLv2 для готовых архивов wheel. Этот файл и `LICENSE.pillow-heif.txt` копируются вместе с библиотеками. При передаче приложения, образа контейнера или общего кеша учитывайте применимость GPL и LGPL, требования к текстам лицензий, предоставлению соответствующих исходников и возможности замены или перелинковки библиотек. Уточните исходные тексты и скрипты сборки именно тех бинарных файлов, которые передаёте. Tool их не предоставляет. Если условия не подходят, укажите свой комплект кодеков через `HeifNativeDirectory`. Проекты компонентов — [libheif](https://github.com/strukturag/libheif/tree/v1.23.7), [libde265](https://github.com/strukturag/libde265/tree/v1.1.3) и [x265](https://github.com/Multicorewareinc/x265/tree/4.3).

**Тестовые материалы.** Фотоколлекции проекта исключены из NuGet. Вместе с 43 образцами [CC0](https://creativecommons.org/publicdomain/zero/1.0/) и 46 образцами [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) храните `tests/Heif.TestData.Sources/LICENSE.md`, `ATTRIBUTION.md`, манифесты и сведения каждого источника. Для CC BY сохраните авторство, источник, ссылку на лицензию, уведомления и историю изменений. Не вводите дополнительные ограничения и не подразумевайте одобрение авторами. В `tests/Fixtures/README.md` и `tests/Fixtures/RealPhotos/README.md` указаны отдельные образцы libheif, собственные файлы, заявление о передаче снимка в общественное достояние и фотографии CC0. При использовании снимков учитывайте права третьих лиц и требования к защите данных.

**HEVC.** Unlicense не предоставляет патентных прав третьих лиц. Оцените условия для своих способов использования и стран распространения отдельно. См. [ответы HEVC Advance](https://accessadvance.com/faq/).

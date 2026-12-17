# ImageSharp.Heif

[![Последняя стабильная версия на NuGet](https://img.shields.io/nuget/v/Seag011.ImageSharp.Heif?logo=nuget&logoColor=white&label=NuGet&labelColor=24292f&color=0969da)](https://www.nuget.org/packages/Seag011.ImageSharp.Heif)

[English](README.md) · **Русский** · [Установка и сборка](docs/ru/readme.build.md) · [API](docs/ru/readme.src.md) · [Тесты](docs/ru/readme.test.md) · [GitHub](https://github.com/Seag011/ImageSharp.Heif)

Библиотека добавляет в ImageSharp чтение и запись фотографий HEIC, коллекций HEIF и анимаций HEICS с кодеком HEVC. Поддерживаются Windows x64 и Linux x64.

## Установка

### 1. Выберите пакет

Обе версии используют имя `Seag011.ImageSharp.Heif` и пространство имён `ImageSharp.Heif`. Выберите одну строку по версии ImageSharp в приложении.

| SixLabors.ImageSharp | Пакет при стандартной сборке | Минимальная версия .NET |
| --- | --- | --- |
| `[3.2.1, 4.0.0)` | `3.2.1` | 6 |
| `[4.1.4, 5.0.0)` | `4.1.4` | 8 |

Для установки из исходников [соберите пакет](#сборка-из-исходников) и [добавьте локальный источник NuGet](docs/ru/readme.build.md#локальный-источник-nuget). Выполните одну команду в каталоге проекта, который будет ссылаться на пакет. Для своей сборки замените весь номер после `--version` на версию из имени файла `.nupkg`.

```shell
# ImageSharp 3
dotnet add package Seag011.ImageSharp.Heif --version 3.2.1

# ImageSharp 4
dotnet add package Seag011.ImageSharp.Heif --version 4.1.4
```

NuGet устанавливает `SixLabors.ImageSharp` автоматически. У пакета `X.Y.Z.N` минимальная версия ImageSharp равна `X.Y.Z`. Если в приложении уже используется более ранняя версия, обновите её или выберите [совместимую сборку](docs/ru/readme.build.md#сборка-для-конкретной-версии-imagesharp).

### 2. Подключите libheif

**Нативные библиотеки в пакет не входят. Автоматическая загрузка выключена.** Добавьте один из двух блоков в `.csproj` со ссылкой на пакет. Это может быть библиотека классов.

Например, если сайт и фоновый сервис используют одну библиотеку обработки изображений через `ProjectReference`, настройте кодеки только в ней. Оба приложения получат файлы в `heif/<rid>/` при сборке и публикации. Промежуточные проекты настраивать не нужно.

**Своя папка с кодеками.** Укажите каталог с libheif 1.23.7 или новее и её зависимостями. Путь отсчитывается от `.csproj`. Для Linux замените путь на `native/linux-x64`.

```xml
<PropertyGroup>
  <HeifNativeDirectory>native/win-x64</HeifNativeDirectory>
</PropertyGroup>
```

**Загрузка при сборке.** Встроенная утилита скачает кодеки, проверит SHA-256 и сохранит их в кеше проекта. На машине сборки нужна среда .NET 8 или новее.

```xml
<PropertyGroup>
  <HeifAutoInstall>true</HeifAutoInstall>
</PropertyGroup>
```

[Состав комплекта, настройка без сети и диагностика](docs/ru/readme.build.md#нативные-библиотеки)

## Пример использования

Зарегистрируйте формат один раз при запуске приложения. Пример читает основное фото коллекции или первый кадр анимации и сохраняет его в JPEG и HEIC.

```csharp
using ImageSharp.Heif;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;

Configuration.Default.Configure(new HeifConfigurationModule());

var options = new DecoderOptions { MaxFrames = 1 };
using Image photo = Image.Load(options, "input.heic");
photo.SaveAsJpeg("photo.jpg");
photo.SaveAsHeic("copy.heic", new HeifEncoder { Quality = 90 });
```

[Примеры работы с потоками, метаданными, коллекциями и анимацией](docs/ru/readme.src.md)

## Сборка из исходников

Выполняйте команды из корня проекта с .NET SDK 10. Собирать или устанавливать libheif для создания пакета не требуется.

**V3 без ключа.** Для ImageSharp 3.0.x и 3.1.x можно собрать адаптер отдельно без Python и ключа Six Labors. Команда ниже создаст `3.1.12`. Для новых приложений используйте актуальную версию своей ветки.

```shell
dotnet pack src/ImageSharp.Heif.V3/ImageSharp.Heif.V3.csproj -c Release -p:HeifImageSharp3Target=3.1.12 -o artifacts/packages/release
```

**Обе версии и утилита.** Установите Python 3.12+ и положите файл `sixlabors.lic` рядом с `ImageSharp.Heif.slnx`. Скрипт найдёт ключ автоматически. Выполните команду для своей ОС.

```powershell
.\build.ps1 -Target pack
```

```bash
./build.sh --target pack
```

Пакеты появятся в `artifacts/packages/release/`. Для Release-сборки V3 с ImageSharp 3.2.0 и выше, V4, всего решения и тестов нужен [ключ Six Labors](docs/ru/readme.build.md#ключ-six-labors). В тестах V3 есть прямая ссылка на ImageSharp 3.2.1.

Без `-Version` скрипт упакует две версии адаптера из `PackageSettings.props`. Для [сборки пяти версий](docs/ru/readme.build.md#сборка-для-конкретной-версии-imagesharp) передайте список явно. [Номера DLL и NuGet](docs/ru/readme.build.md#версии-dll-и-nuget) задаются независимо. [Порядок работы с Git](docs/ru/readme.build.md#коммиты-и-релизы-в-git) описан в руководстве по сборке.

## Поддержка проекта

- Я разрабатываю библиотеку в первую очередь для собственных задач.
- Я делюсь тем, чем уже пользуюсь или что считаю полезным для других.
- Я исправляю ошибки, когда у меня есть время и интерес к задаче.
- Я не обещаю сроков реализации новых функций.
- Если я решу прекратить развитие проекта, я заранее предупрежу пользователей в README.

## Ресурсы

Декодер хранит в памяти входные данные и преобразует изображение в RGBA с 8 битами на канал. Пиксели одного кадра 4032 × 3024 занимают около 46,5 МиБ без учёта буферов кодека. Для чтения размеров и метаданных используйте `Image.Identify`. Для одного снимка задайте `MaxFrames = 1`.

## Лицензия

Код библиотеки, утилита, скрипты и документация распространяются по [The Unlicense](LICENSE). У ImageSharp, нативных кодеков и тестовых фотографий [свои условия использования](THIRD-PARTY-NOTICES.md).

## Отказ от ответственности

Библиотека предоставляется «как есть», без гарантий. Сохраняйте оригиналы и проверяйте результат преобразования. [Полный текст](DISCLAIMER.md)

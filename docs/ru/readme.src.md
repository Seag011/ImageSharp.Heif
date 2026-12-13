# HEIF и HEIC в ImageSharp

[English](../en/readme.src.md) · **Русский**  |  [ImageSharp.Heif](../../README.ru.md) · [Сборка](readme.build.md) · [Тесты](readme.test.md)

## Регистрация формата

[Подключите пакет](../../README.ru.md#установка) и [настройте libheif](readme.build.md#нативные-библиотеки) в проекте со ссылкой на пакет. Обе ветки используют пространство имён `ImageSharp.Heif`.

Добавьте директивы `using` из примера. Вызовите `Configure` один раз при запуске. Каждый следующий пример можно выполнить отдельно после регистрации.

```csharp
using System;
using System.IO;
using System.Threading;
using ImageSharp.Heif;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.PixelFormats;

Configuration.Default.Configure(new HeifConfigurationModule());
```

Модуль регистрирует `HeifFormat.Instance`, `HeifImageFormatDetector`, `HeifDecoder` и `HeifEncoder`. Формат определяется по идентификаторам HEVC в заголовке, в том числе в списке совместимых форматов обычного контейнера HEIF. Поддерживаются расширения `.heic`, `.heif`, `.hif`, `.heics` и `.heifs`. AVIF исключён. При сохранении по расширению ImageSharp выбирает энкодер.

Детектор ожидает блок `ftyp` в начале данных. Он ищет `heic`, `heix`, `hevc` или `hevx` и исключает `avif` и `avis`. Для определения формата по заголовку libheif не загружается. Для `Identify`, чтения пикселей и записи она нужна.

## Какой метод выбрать

| Задача | API |
| --- | --- |
| Определить формат по содержимому | `Image.DetectFormat` или `Image.DetectFormatAsync` |
| Узнать размеры и прочитать метаданные без декодирования пикселей | `Image.Identify` или `Image.IdentifyAsync` |
| Загрузить пиксели и кадры | `Image.Load`, `Image.Load<TPixel>` и их асинхронные варианты |
| Сохранить средствами ImageSharp | `image.Save` или `image.SaveAsync` с расширением, форматом или энкодером |
| Явно записать HEVC | `image.SaveAsHeif`, `image.SaveAsHeic`, `image.SaveAsHeifAsync` или `image.SaveAsHeicAsync` с путём или потоком |
| Выбрать элемент по ID или дорожку HEIF | `HeifDecoder.Instance.Identify` и `Decode<TPixel>` с параметрами `HeifDecoderOptions` |

## Уменьшение и конвертация фотографии

Загрузите один кадр без профилей EXIF, XMP и ICC. При `SkipMetadata = true` адаптер сохраняет технические сведения HEIF, например размер и ID снимка. Тип `Rgba32` позволяет сохранить прозрачность в PNG.

```csharp
var options = new DecoderOptions
{
    MaxFrames = 1,
    TargetSize = new Size(1600, 1600),
    SkipMetadata = true
};

using Image<Rgba32> photo = Image.Load<Rgba32>(options, "photo.heic");
photo.Save("resized.heif");
photo.SaveAsHeic("preview.heic", new HeifEncoder { Quality = 85 });
photo.SaveAsPng("preview.png");
```

`SaveAsHeif` и `SaveAsHeic` используют один энкодер. Сначала учитывается энкодер, переданный в вызов, затем зарегистрированный в конфигурации изображения. Если оба отсутствуют, создаётся стандартный `HeifEncoder`. `SaveAsHeifAsync` и `SaveAsHeicAsync` работают одинаково. Оба принимают путь или поток, необязательный энкодер и токен отмены.

## Локальная конфигурация

В сервисе или библиотеке можно настроить HEIF без изменения `Configuration.Default`. Пример работает и без глобальной регистрации из начала руководства.

```csharp
var decoder = new HeifDecoder(new HeifDecoderOptions
{
    MaxInputBytes = 64 * 1024 * 1024,
    MaxPixels = 40_000_000,
    MaxFrameCount = 100
});
var encoder = new HeifEncoder { Quality = 92 };
var config = new Configuration(new HeifConfigurationModule(decoder, encoder));
var options = new DecoderOptions { Configuration = config, MaxFrames = 1 };

using Image photo = Image.Load(options, "photo.heic");
photo.SaveAsHeif("local.heif");
```

Эта конфигурация содержит только HEIF. Для других форматов подключите соответствующие модули ImageSharp. Для изоляции создавайте новый `Configuration`, поскольку `Configuration.Default.Clone()` сохраняет общий менеджер форматов. При использовании зарегистрированного декодера общие настройки берутся из `DecoderOptions`, переданных в `Image.Load` или `Image.Identify`.

## Буферы и потоки

Декодер можно вызывать напрямую без регистрации. Синхронные методы `Identify`, `Decode` и `Decode<TPixel>` принимают путь, поток или `ReadOnlySpan<byte>`. Чтобы переопределить настройки экземпляра для одного вызова, передайте `HeifDecoderOptions` первым аргументом. Вызов без указания типа пикселя возвращает `Image<Rgba32>`.

```csharp
byte[] bytes = File.ReadAllBytes("photo.heic");
HeifDecoder decoder = HeifDecoder.Instance;
ImageInfo header = decoder.Identify(bytes);
using Image<Rgb24> photo = decoder.Decode<Rgb24>(bytes.AsSpan());

using var buffer = new MemoryStream();
photo.SaveAsHeif(buffer, new HeifEncoder { Quality = 90 });
buffer.Position = 0;
using Image copy = decoder.Decode(buffer);
Console.WriteLine($"{header.Size} -> {copy.Size}");
```

Декодер проверяет `MaxInputBytes` до копирования среза. Переданные потоки остаются открытыми. Поддерживаются и потоки без перемотки. Если перемотка доступна, перед повторным чтением верните поток на нужную позицию. Зарегистрируйте модуль, если вашему коду нужно значение `Metadata.DecodedImageFormat`, которое заполняет ImageSharp.

При чтении потока адаптер закрепляет буфер на время работы libheif. Если длина известна, он сразу выделяет место для оставшихся байтов. Копии всего файла после чтения нет. Память для пикселей и буферы самой ImageSharp учитывайте отдельно.

### Асинхронный ввод и вывод

```csharp
using var cancellation = new CancellationTokenSource();
CancellationToken token = cancellation.Token;
await using var input = File.OpenRead("photo.heic");
await using var output = File.Create("async.heic");

using Image photo = await Image.LoadAsync(input, token);
await photo.SaveAsHeicAsync(output, new HeifEncoder { Quality = 90 }, token);
await photo.SaveAsHeifAsync("copy.heif", token);
```

Для прямого асинхронного чтения используйте `IdentifyAsync` или `DecodeAsync<TPixel>` с параметрами и потоком. В сервисе передавайте токен отмены вызывающего кода. Отмена проверяется между нативными вызовами, при копировании строк пикселей и при записи. Уже начатый нативный вызов HEVC завершится до обработки отмены.

## Метаданные и выбор кадров

```csharp
ImageInfo info = Image.Identify("collection.heic");
HeifMetadata source = info.GetHeifMetadata();
Console.WriteLine($"{source.FrameCount} pictures, primary ID {source.PrimaryItemId}");

foreach (var entry in info.FrameMetadataCollection)
{
    HeifFrameMetadata frame = entry.GetHeifFrameMetadata();
    Console.WriteLine($"{frame.ItemId}  {frame.OriginalSize}  {frame.BitDepth}  {frame.ChromaSubsampling}");
}
```

### Метаданные изображения

Метод `GetHeifMetadata()` доступен у `ImageInfo`, `Image` и `ImageMetadata`. Он возвращает `HeifMetadata` для всего изображения.

| Свойство | Значение |
| --- | --- |
| `FrameCount` | Число изображений в источнике до применения `MaxFrames` или `ItemId`. Число выбранных кадров дают `info.FrameMetadataCollection.Count` и `image.Frames.Count`. |
| `PrimaryItemId`, `RootItemId` | ID основного фото в контейнере и первого выбранного фото. Кадр временной дорожки не имеет ID отдельного снимка. |
| `IsSequence`, `RepeatCount` | Выбрана ли дорожка с длительностями кадров и сколько раз её воспроизвести. Ноль означает бесконечный повтор. |
| `BitDepth`, `HasAlpha` | Исходная битность яркости первого выбранного изображения, если она известна, и наличие альфа-канала хотя бы у одного выбранного изображения. |

### Метаданные кадра

Для отдельного кадра вызовите `image.Frames[i].GetHeifFrameMetadata()`. У объекта `ImageFrameMetadata` из `Identify` есть тот же метод. Оба возвращают `HeifFrameMetadata`.

| Свойство | Значение |
| --- | --- |
| `BitDepth`, `HasAlpha` | Исходная битность яркости и наличие альфа-канала у этого кадра. |
| `ItemId`, `OriginalSize`, `Duration` | ID кадра, видимые размеры до дополнения полями и масштабирования, длительность показа. Для фотографий длительность равна нулю. |
| `ChromaBitDepth`, `ChromaSubsampling` | Исходная битность цветности и схема субдискретизации кадра. Поддерживаются монохром, 4:2:0, 4:2:2 и 4:4:4. |
| `ThumbnailCount`, `DepthImageCount`, `AuxiliaryImageCount` | Число миниатюр, карт глубины и прочих вспомогательных изображений кадра. Последний счётчик исключает глубину и альфу. |
| `HasContainerOrientation`, `AppliedExifOrientation` | Наличие ориентации в контейнере и операция EXIF, применённая адаптером. Единица означает отсутствие дополнительного преобразования. |

### Выбор снимка по ID

При чтении коллекции первым идёт основное фото, затем остальные изображения верхнего уровня в порядке libheif. Пример выбирает последний элемент из результата `Identify`. ID действуют внутри файла и могут измениться после кодирования.

```csharp
var decoder = HeifDecoder.Instance;
var options = new HeifDecoderOptions { Mode = HeifDecodingMode.Collection };
ImageInfo info = decoder.Identify(options, "collection.heic");
var last = info.FrameMetadataCollection[^1].GetHeifFrameMetadata();

using Image photo = decoder.Decode(options with { ItemId = last.ItemId }, "collection.heic");
photo.SaveAsHeic("selected.heic");
```

`ItemId` должен указывать на изображение верхнего уровня и отличаться от нуля. Он выбирает один снимок в режиме `Auto` или `Collection`. Если нужно только основное фото, укажите `MaxFrames = 1` в режиме коллекции.

### Как прочитать обложку вместо первого кадра

При наличии дорожки изображений `pict` режим `HeifDecodingMode.Auto` отдаёт ей приоритет. В таком файле `MaxFrames = 1` выберет первый кадр дорожки. Чтобы прочитать обложку, если она есть, используйте `Collection`. Режим `Sequence` требует наличия дорожки изображений.

```csharp
var options = new HeifDecoderOptions
{
    Mode = HeifDecodingMode.Collection,
    GeneralOptions = new DecoderOptions { MaxFrames = 1 }
};
await using var stream = File.OpenRead("sequence.heics");
using var poster = await HeifDecoder.Instance.DecodeAsync<Rgba32>(options, stream);
poster.SaveAsHeic("poster.heic");
```

Декодер читает один цикл в порядке воспроизведения по таблице времени `stts`. Поддерживаются обычные дорожки изображений. Фрагментированные дорожки, видеодорожки `vide`, монтажные операции и синхронизация нескольких дорожек не поддерживаются.

## Запись коллекций и анимаций

### Выбор основного снимка

Возьмите коллекцию минимум из двух изображений. `PrimaryFrameIndex` задаёт индекс кадра ImageSharp с нуля. При следующем чтении новый основной снимок окажется первым.

```csharp
using var photos = Image.Load<Rgba32>("collection.heic");
photos.SaveAsHeif("reordered.heic", new HeifEncoder
{
    Mode = HeifEncodingMode.Collection,
    PrimaryFrameIndex = 1,
    PreserveFrameSizes = true
});
```

У всех кадров ImageSharp общий холст. Каждый снимок размещается в левом верхнем углу. Декодер дополняет кадры до наибольшей выбранной ширины и высоты, заполняя поля прозрачным цветом в RGBA или чёрным в RGB. Если размер холста сохранён, `PreserveFrameSizes` убирает нетронутые поля при записи. Значение `false` сохраняет весь холст для каждого снимка.

### Создание анимации

Задайте длительность каждого кадра и запишите дорожку. В этом примере красный и синий кадры сменяют друг друга в бесконечном цикле.

```csharp
using var animation = new Image<Rgba32>(320, 240, new Rgba32(220, 30, 30));
animation.Frames.CreateFrame(new Rgba32(30, 30, 220));
animation.Frames[0].GetHeifFrameMetadata().Duration = TimeSpan.FromMilliseconds(100);
animation.Frames[1].GetHeifFrameMetadata().Duration = TimeSpan.FromMilliseconds(250);

animation.SaveAsHeif("animation.heics", new HeifEncoder
{
    Mode = HeifEncodingMode.Sequence,
    RepeatCount = 0
});

using Image decoded = Image.Load("animation.heics");
Console.WriteLine(decoded.Frames[1].GetHeifFrameMetadata().Duration);
```

У последовательности может быть связанная дорожка прозрачности. Энкодер не переносит в дорожку звук, обложку и отдельные профили EXIF, XMP и ICC. Некоторые энкодеры дополняют ширину и высоту кадра до значений, кратных восьми. Адаптер возвращает видимую область. Для совместимости с декодерами, которые показывают всю поверхность, выбирайте размеры, кратные восьми.

При конвертации через анимированные GIF, WebP и PNG число повторов и длительности переносятся с точностью целевого формата. Шаг времени GIF равен 10 мс. Перенос времени кадров WebP и APNG требует ImageSharp 3.1+ или 4.x. В 3.0.x используйте свойства HEIF или метаданные GIF.

### Параметры энкодера

| Параметр `HeifEncoder` | По умолчанию | Действие |
| --- | --- | --- |
| `Quality` | `90` | Качество HEVC с потерями от 0 до 100. Даже при 100 значения RGB могут измениться. Для непрозрачного снимка альфа-канал не записывается. При кодировании прозрачности её значения тоже могут немного измениться. |
| `Mode` | `Auto` | Один кадр записывается как фото. Если у нескольких кадров есть длительности, явно заданы повторы или источником была анимация, создаётся последовательность. Коллекция HEIF без длительностей остаётся коллекцией. Для новых кадров без времени явно укажите `Collection` или `Sequence`. |
| `PrimaryFrameIndex` | `0` | Индекс основного фото. Для последовательности допустим только ноль. |
| `PreserveFrameSizes` | `true` | Восстанавливать исходные размеры снимков, если это возможно. |
| `DefaultFrameDuration` | `100 мс` | Положительная длительность для кадров последовательности с нулевым временем. Отрицательная длительность кадра недопустима. |
| `RepeatCount` | `null` | Унаследовать число показов от источника. Значение 1 задаёт один показ, 0 — бесконечный цикл. В последовательности `uint.MaxValue` недопустим. |
| `SkipMetadata` | `false` | При включении исключает профили фотографий из записи. |
| `MaxFrameCount`, `MaxPixels` | `4096`, `100 000 000` | Ограничивают число кадров и суммарное число пикселей холста до обрезки полей. |

Расширение файла само по себе не переключает режим между коллекцией и последовательностью. Если тип записи важен, укажите его явно.

Для новых кадров без длительности и без исходного формата режим `Auto` может вызвать `NotSupportedException`. Укажите `Mode = HeifEncodingMode.Collection` для набора фотографий или `Mode = HeifEncodingMode.Sequence` для дорожки с заданной длительностью кадров.

Для анимаций с пикселями без альфа-канала, например `Rgb24`, энкодер пропускает проверку прозрачности. В `Rgba32` он проверяет альфа-канал напрямую до первого прозрачного пикселя. libheif определяет наличие дорожки прозрачности при записи первого кадра, поэтому учитываются и следующие кадры.

## Цвет и ориентация

- libheif применяет поворот и отражение из контейнера. Если `irot` и `imir` отсутствуют, адаптер по умолчанию учитывает все восемь ориентаций EXIF при `UseExifOrientation = true`. Это действует и при `SkipMetadata = true`. Значение `UseExifOrientation = false` оставляет только преобразования контейнера. При чтении адаптер удаляет тег ориентации, чтобы исключить повторный поворот. При записи энкодер применяет поворот или отражение к копии снимка.
- Для фото поддерживаются EXIF, XMP и ICC. Для первого снимка используйте `image.Metadata`, для остальных — метаданные кадров. В ImageSharp 4 доступны режимы работы с профилями `Preserve` и `Compact`. Режим `Convert` вызывает `NotSupportedException`.
- Адаптер преобразует пиксели в RGBA с 8 битами на канал даже для 10-битных и HDR-источников. Выбор `TPixel` с большей точностью не восстановит потерянные биты. Миниатюры, карты глубины и карты усиления яркости не становятся обычными кадрами и не копируются при сохранении.

## Ограничения декодера

| Ограничение `HeifDecoderOptions` | По умолчанию | Что учитывается |
| --- | --- | --- |
| `MaxInputBytes` | 256 МиБ | Закодированные данные во входном буфере. Минимум 16 байт. |
| `MaxPixels` | 100 000 000 | Все выбранные кадры вместе с полями до уменьшения по `TargetSize`. |
| `MaxFrameCount` | 4096 | Число выбранных кадров. При превышении возникает ошибка. Чтобы прочитать только начало, задайте `GeneralOptions.MaxFrames`. |
| `MaxMetadataBytes` | 16 МиБ | Суммарный размер прочитанных метаданных выбранных изображений. |
| `MaxNativeMemoryBytes` | 1 ГиБ | Лимиты нативной памяти для контекста чтения. Остальные ограничения libheif продолжают действовать. |

При загрузке файлов на сервер ограничивайте также размер запроса. ImageSharp может буферизовать поток без перемотки до вызова адаптера. Освобождайте изображения после работы через `using`.

## Диагностика

```csharp
Console.WriteLine(HeifRuntime.LibraryName);
Console.WriteLine(HeifRuntime.Version);
Console.WriteLine($"HEVC decode {HeifRuntime.CanDecode}, encode {HeifRuntime.CanEncode}");
```

Исключение `HeifCodecException` содержит коды libheif в `ErrorCode` и `SuberrorCode`. При неверных размерах или превышении лимитов выбора кадров возможно `InvalidImageContentException`. Если формат не распознан, ImageSharp выдаёт `UnknownImageFormatException`.

В ImageSharp 3.2.1 и 4.1.4 присваивание пустого или некорректного профиля EXIF, ICC или XMP может вызвать `ArgumentException`. Если нужны только пиксели, используйте `DecoderOptions.SkipMetadata = true`. Для ориентации адаптер всё ещё может читать EXIF. Чтобы отключить и это чтение, дополнительно задайте `HeifDecoderOptions.UseExifOrientation = false`. Тогда снимки с поворотом только в EXIF могут отображаться иначе.

При `DllNotFoundException` проверьте каталог `heif/<rid>` рядом с приложением и запустите `heif doctor --path <каталог>` из отдельного Tool. Для собственной сборки укажите в `HEIF_LIBRARY_PATH` абсолютный путь к файлу libheif 1.23.7+ до первого обращения к библиотеке и перезапустите процесс. Для чтения проверьте `CanDecode`, для записи — `CanEncode`. См. [диагностику загрузки библиотек](readme.build.md#диагностика).

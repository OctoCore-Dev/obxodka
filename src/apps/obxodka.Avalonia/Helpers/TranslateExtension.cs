using System.Collections.Concurrent;
using Avalonia.Data;
using Avalonia.Markup.Xaml;
using Avalonia.Metadata;
using Avalonia.Threading;

namespace obxodka.Avalonia.Helpers;

//реактивный источник локализованных строк для живого обновления axaml-привязок при смене языка
public sealed class LocSource
{
    private readonly ConcurrentDictionary<string, LocalizedEntry> _entries = new(StringComparer.Ordinal);

    public static LocSource Instance { get; } = new();

    private LocSource()
    {
        LocalizationService.LanguageChanged += OnLanguageChanged;
    }

    public string this[string key] => LocalizationService.Get(key, key);

    //возвращает или создаёт реактивный узел для конкретного ключа
    public LocalizedEntry GetEntry(string key) =>
        _entries.GetOrAdd(key, static k => new LocalizedEntry(k));

    private void OnLanguageChanged()
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            NotifyAllEntries();
            return;
        }

        Dispatcher.UIThread.Post(NotifyAllEntries);
    }

    private void NotifyAllEntries()
    {
        foreach (var entry in _entries.Values)
        {
            entry.RaiseChanged();
        }
    }
}

//axaml-расширение {loc:Translate KeyName} для автоматической локализации интерфейса avalonia
public sealed class TranslateExtension : MarkupExtension
{
    public TranslateExtension()
    {
    }

    public TranslateExtension(string key) => Key = key;

    [Content]
    public string Key { get; set; } = string.Empty;

    public override object ProvideValue(IServiceProvider serviceProvider) =>
        new ReflectionBinding(nameof(LocalizedEntry.Value))
        {
            Source = LocSource.Instance.GetEntry(Key),
            Mode = BindingMode.OneWay
        };
}

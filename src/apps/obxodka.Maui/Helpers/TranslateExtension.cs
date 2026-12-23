using System.Collections.Concurrent;

namespace obxodka.Helpers;

//реактивный источник локализованных строк для живого обновления xaml-привязок при смене языка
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
        if (MainThread.IsMainThread)
        {
            NotifyAllEntries();
            return;
        }

        MainThread.BeginInvokeOnMainThread(NotifyAllEntries);
    }

    private void NotifyAllEntries()
    {
        foreach (var entry in _entries.Values)
        {
            entry.RaiseChanged();
        }
    }
}

//xaml-расширение {loc:Translate KeyName} для автоматической локализации интерфейса maui
[ContentProperty(nameof(Key))]
[AcceptEmptyServiceProvider]
public sealed class TranslateExtension : IMarkupExtension<BindingBase>
{
    public string Key { get; set; } = string.Empty;

    public BindingBase ProvideValue(IServiceProvider serviceProvider) =>
        BindingBase.Create<LocalizedEntry, string>(
            static entry => entry.Value,
            BindingMode.OneWay,
            source: LocSource.Instance.GetEntry(Key));

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) =>
        ProvideValue(serviceProvider);
}

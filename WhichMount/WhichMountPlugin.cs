using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using DalamudInjector;
using WhichMount.ComponentInjector;
using WhichMount.Models;
using WhichMount.UI;

namespace WhichMount;

#pragma warning disable CA1416

public class WhichMountPlugin : IDalamudPlugin
{
    public string Name => "Which Mount";

    public readonly WindowSystem WindowSystem = new("WhichMount");

    private readonly IDalamudPluginInterface _pluginInterface;
    private readonly Configuration _configuration;
    private readonly ServiceInstaller _serviceInstaller;
    private readonly ServiceManager _service;
    private readonly ComponentContainer _container;
    private readonly ConfigWindow _configWindow;
    private readonly MountListWindow _mountListWindow;

    public WhichMountPlugin(IDalamudPluginInterface pluginInterface)
    {
        _pluginInterface = pluginInterface;
        _configuration = pluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        _configuration.Initialize(pluginInterface);

        _serviceInstaller = new ServiceInstaller(pluginInterface);
        _service = _serviceInstaller.Service;
        _container = _service.Container;
        _container.BindInstance(this);
        _container.BindInstance(pluginInterface);
        _container.BindInstance(_configuration);

        _container.Bind<CacheContainer>();
        _container.Bind<StorePriceProvider>();
        _container.Bind<MountItemMap>();
        _container.Bind<NativeMountLinkHandler>();
        _container.Bind<MarkerMountLinkHandler>();
        _container.Bind<MountChatLinks>();
        _container.Bind<MountTrackContainer>();
        _container.Bind<TotemTracker>();
        _container.Bind<MountDatabaseTab>();
        _container.Bind<MountTracksTab>();
        _container.Bind<MountListWindow>();
        _container.Bind<ChatView>();
        _container.Bind<ContextMenuHandler>();
        _container.Bind<MountInfoTooltip>();
        _container.Bind<ConfigWindow>();
        _container.Bind<CommandHandler>();

        _configWindow = _container.Resolve<ConfigWindow>();
        _mountListWindow = _container.Resolve<MountListWindow>();
        WindowSystem.AddWindow(_configWindow);
        WindowSystem.AddWindow(_mountListWindow);

        pluginInterface.UiBuilder.Draw += WindowSystem.Draw;
        pluginInterface.UiBuilder.OpenConfigUi += _configWindow.Toggle;
        pluginInterface.UiBuilder.OpenMainUi += _mountListWindow.Toggle;
    }

    public void Dispose()
    {
        _pluginInterface.UiBuilder.Draw -= WindowSystem.Draw;
        _pluginInterface.UiBuilder.OpenConfigUi -= _configWindow.Toggle;
        _pluginInterface.UiBuilder.OpenMainUi -= _mountListWindow.Toggle;
        WindowSystem.RemoveAllWindows();

        _service.Dispose();
    }
}

#pragma warning restore CA1416

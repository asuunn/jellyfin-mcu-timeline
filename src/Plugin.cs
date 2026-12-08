using System;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.McuTimeline;

public class Plugin : BasePlugin<BasePluginConfiguration>
{
    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
    }

    public override string Name => "Marvel Cinematic Universe (Chronological)";

    public override string Description => "Keeps a collection of your MCU films in story order. By asuunn.";

    public override Guid Id => Guid.Parse("7d0b6f3e-2c51-4a8e-9a57-1f4f0c9b8d21");
}

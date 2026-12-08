using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Enums;
using MediaBrowser.Controller.Collections;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.McuTimeline;

public class UpdateCollectionTask : IScheduledTask
{
    private const string CollectionName = "MCU Timeline Order";

    private readonly ILibraryManager _library;
    private readonly ICollectionManager _collections;
    private readonly ILogger<UpdateCollectionTask> _logger;

    public UpdateCollectionTask(
        ILibraryManager library,
        ICollectionManager collections,
        ILogger<UpdateCollectionTask> logger)
    {
        _library = library;
        _collections = collections;
        _logger = logger;
    }

    public string Name => "Update MCU timeline collection";

    public string Key => "McuTimelineUpdate";

    public string Description => "Rebuilds the MCU collection from the films in your library.";

    public string Category => "MCU Timeline";

    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers() => new[]
    {
        new TaskTriggerInfo { Type = TaskTriggerInfoType.StartupTrigger },
        new TaskTriggerInfo { Type = TaskTriggerInfoType.IntervalTrigger, IntervalTicks = TimeSpan.FromHours(12).Ticks },
    };

    public async Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
    {
        var movies = _library.GetItemList(new InternalItemsQuery
        {
            IncludeItemTypes = new[] { BaseItemKind.Movie },
            Recursive = true,
            IsVirtualItem = false,
        });

        var ids = new List<Guid>();
        foreach (var film in Timeline.Films)
        {
            var match = movies.FirstOrDefault(m => Timeline.Matches(film, m.Name, m.OriginalTitle, m.ProductionYear));
            if (match is null)
            {
                _logger.LogInformation("MCU Timeline: not found in library: {Title} ({Year})", film.Titles[0], film.Year);
            }
            else
            {
                ids.Add(match.Id);
            }
        }

        _logger.LogInformation("MCU Timeline: matched {Count} of {Total} films", ids.Count, Timeline.Films.Length);

        if (ids.Count == 0)
        {
            return;
        }

        cancellationToken.ThrowIfCancellationRequested();

        var collection = _library.GetItemList(new InternalItemsQuery
        {
            IncludeItemTypes = new[] { BaseItemKind.BoxSet },
            Recursive = true,
        }).OfType<BoxSet>().FirstOrDefault(c => c.Name == CollectionName);

        collection ??= await _collections.CreateCollectionAsync(new CollectionCreationOptions
        {
            Name = CollectionName,
            IsLocked = true,
        }).ConfigureAwait(false);

        // "Default" keeps the order films were added, instead of sorting by release date.
        if (collection.DisplayOrder != "Default")
        {
            collection.DisplayOrder = "Default";
            await collection.UpdateToRepositoryAsync(ItemUpdateType.MetadataEdit, cancellationToken).ConfigureAwait(false);
        }

        var current = collection.LinkedChildren.Select(c => c.ItemId ?? Guid.Empty).ToList();
        if (!current.SequenceEqual(ids))
        {
            if (current.Count > 0)
            {
                await _collections.RemoveFromCollectionAsync(collection.Id, current).ConfigureAwait(false);
            }

            await _collections.AddToCollectionAsync(collection.Id, ids).ConfigureAwait(false);
        }

        progress.Report(100);
    }
}

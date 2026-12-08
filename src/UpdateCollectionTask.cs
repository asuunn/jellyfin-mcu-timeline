using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Enums;
using MediaBrowser.Controller.Collections;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.McuTimeline;

public class UpdateCollectionTask : IScheduledTask
{
    private const string CollectionName = "Marvel Cinematic Universe (Chronological)";

    // Only used when the collection has no description yet.
    private const string CollectionOverview =
        "Every Marvel Cinematic Universe film in story order, from Captain America's origins in the 1940s onwards.";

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

        await AddDetails(collection, cancellationToken).ConfigureAwait(false);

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

    // Fills in the description and pictures, without overwriting ones you have set.
    private static async Task AddDetails(BoxSet collection, CancellationToken cancellationToken)
    {
        if (collection.PremiereDate is null)
        {
            collection.PremiereDate = new DateTime(2008, 5, 2, 0, 0, 0, DateTimeKind.Utc);
            collection.ProductionYear = 2008;
            await collection.UpdateToRepositoryAsync(ItemUpdateType.MetadataEdit, cancellationToken).ConfigureAwait(false);
        }
        if (string.IsNullOrWhiteSpace(collection.Overview))
        {
            collection.Overview = CollectionOverview;
            await collection.UpdateToRepositoryAsync(ItemUpdateType.MetadataEdit, cancellationToken).ConfigureAwait(false);
        }

        await AddImage(collection, ImageType.Primary, "poster.jpg", cancellationToken).ConfigureAwait(false);
        await AddImage(collection, ImageType.Backdrop, "backdrop.jpg", cancellationToken).ConfigureAwait(false);
    }

    private static async Task AddImage(BoxSet collection, ImageType type, string fileName, CancellationToken cancellationToken)
    {
        if (collection.HasImage(type))
        {
            return;
        }

        using var source = typeof(UpdateCollectionTask).Assembly.GetManifestResourceStream(fileName);
        if (source is null)
        {
            return;
        }

        var path = Path.Combine(collection.Path, fileName);
        using (var target = File.Create(path))
        {
            await source.CopyToAsync(target, cancellationToken).ConfigureAwait(false);
        }

        collection.SetImagePath(type, path);
        await collection.UpdateToRepositoryAsync(ItemUpdateType.ImageUpdate, cancellationToken).ConfigureAwait(false);
    }
}

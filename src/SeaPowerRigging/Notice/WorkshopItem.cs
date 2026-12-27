using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using SeaPower;
using Steamworks;
using UnityEngine;

namespace Rats.Rigging.Notice;

/// <summary>
/// A Workshop item a mod's notice offers to get: subscribe, wait for Steam's download, switch it on in the game's mod list, the
/// way the Mods menu does it. Only ever called from a button the player clicked.
/// </summary>
public sealed class WorkshopItem
{
    private const float DownloadSeconds = 600f;

    public const string StateOn = "switched on";

    public WorkshopItem(ulong id, string name)
    {
        Id = id;
        Name = name;
    }

    public ulong Id { get; }

    public string Name { get; }

    /// <summary>
    /// Where the item stands in the game's mod list: ticked is what the Mods menu shows as switched on. The words go into the log, so
    /// a box that shows although the player ticked the item says what the game's list had.
    /// </summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public string State()
    {
        SearchDirectory dir = Entry(Singleton<FileManager>.Instance.Directories);
        return dir == null ? "not in the game's mod list" : dir.IsChecked ? StateOn : "in the game's mod list but switched off";
    }

    /// <summary>The item's page in the Steam client.</summary>
    public void OpenPage() => Application.OpenURL($"steam://url/CommunityFilePage/{Id}");

    /// <summary>What came of <see cref="Get"/>. Failure is null when every item is there and switched on.</summary>
    public sealed class Result
    {
        public bool Cancelled { get; internal set; }

        /// <summary>The first item that did not make it, or null.</summary>
        public WorkshopItem Failed { get; internal set; }

        public string Failure { get; internal set; }

        /// <summary>The failed item is on disk; only switching it on did not work.</summary>
        public bool Downloaded { get; internal set; }
    }

    /// <summary>
    /// Gets the items one after the other with the progress in the box, for a coroutine. <paramref name="first"/> puts them on top of
    /// the mod list (a library the other mods need), else they go to its end. The result comes to <paramref name="done"/>.
    /// </summary>
    public static IEnumerator Get(IReadOnlyList<WorkshopItem> items, MenuBox box, RigLog log, bool first, Action<Result> done)
    {
        var result = new Result();
        box.Show("Getting " + items[0].Name + " from the Steam Workshop ...", new MenuBox.Button("Cancel", () =>
        {
            result.Cancelled = true;
            log.Info("Cancelled while downloading.");
        }));
        // All at once, so Steam loads them side by side; the wait below then goes through them in order.
        foreach (WorkshopItem item in items)
            Try(result, item, () => item.Subscribe(log));
        for (int i = 0; i < items.Count && result.Failed == null && !result.Cancelled; i++)
            yield return Wait(items[i], items.Count > 1 ? $" ({i + 1} of {items.Count})" : "", box, log, first, result);
        if (!result.Cancelled)
            box.Close();
        done(result);
    }

    private static IEnumerator Wait(WorkshopItem item, string count, MenuBox box, RigLog log, bool first, Result result)
    {
        string folder = null;
        float until = Time.realtimeSinceStartup + DownloadSeconds;
        while (!result.Cancelled && result.Failed == null)
        {
            Try(result, item, () =>
            {
                folder = item.Installed();
                if (folder == null)
                    box.SetText($"Getting {item.Name}{count} from the Steam Workshop ... {item.Progress()}");
            });
            if (folder != null || result.Failed != null)
                break;
            if (Time.realtimeSinceStartup > until)
                Fail(result, item, "Steam took too long");
            else
                yield return new WaitForSecondsRealtime(0.5f);
        }
        if (folder == null)
            yield break;
        result.Downloaded = true;
        Try(result, item, () => item.SwitchOn(folder, first));
        if (result.Failed == null)
        {
            result.Downloaded = false;
            log.Info($"{item.Name} is on disk ({folder}) and switched on in the game's mod list.");
        }
    }

    private static void Try(Result result, WorkshopItem item, Action step)
    {
        if (result.Failed != null)
            return;
        try
        {
            step();
        }
        catch (Exception e)
        {
            Fail(result, item, e.Message);
        }
    }

    private static void Fail(Result result, WorkshopItem item, string why)
    {
        result.Failed = item;
        result.Failure = why;
    }

    /// <summary>The item's Workshop folder once Steam has it complete, else null.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private string Installed()
    {
        var item = new PublishedFileId_t(Id);
        var state = (EItemState)SteamUGC.GetItemState(item);
        if (!state.HasFlag(EItemState.k_EItemStateSubscribed) || !state.HasFlag(EItemState.k_EItemStateInstalled) ||
            state.HasFlag(EItemState.k_EItemStateDownloading) || state.HasFlag(EItemState.k_EItemStateDownloadPending) ||
            state.HasFlag(EItemState.k_EItemStateNeedsUpdate))
            return null;
        if (!SteamUGC.GetItemInstallInfo(item, out _, out string path, 1024u, out _) || !Directory.Exists(path))
            return null;
        return path;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void Subscribe(RigLog log)
    {
        if (!SteamManager.Initialized)
            throw new InvalidOperationException("Steam is not running");
        if (Installed() != null)
            return;
        if (!SteamUser.BLoggedOn())
            throw new InvalidOperationException("Steam is offline");
        var item = new PublishedFileId_t(Id);
        SteamUGC.SubscribeItem(item);
        SteamUGC.DownloadItem(item, true);
        log.Info($"Subscribed to {Name}; Steam downloads it.");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private string Progress() =>
        SteamUGC.GetItemDownloadInfo(new PublishedFileId_t(Id), out ulong done, out ulong total) && total > 0 ? $"{done * 100 / total} %" : "";

    /// <summary>The item switched on in the game's mod list and the list saved, the way the Mods menu does it.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private void SwitchOn(string itemFolder, bool first)
    {
        FileManager files = Singleton<FileManager>.Instance;
        TrulyObservableCollection<SearchDirectory> list = files.Directories;
        SearchDirectory entry = Entry(list);
        if (entry == null)
        {
            entry = new SearchDirectory(new DirectoryInfo(itemFolder), isActive: true, isEditable: true, new PublishedFileId_t(Id));
            list.Insert(first ? 0 : list.Count, entry);
        }
        entry.IsChecked = true;
        files.SaveDirectories(list);
    }

    private SearchDirectory Entry(IEnumerable<SearchDirectory> list) => list.FirstOrDefault(d => d.steamId.m_PublishedFileId == Id);
}

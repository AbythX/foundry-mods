using System.Collections.Generic;
using System.Linq;

using C3;

using UnityEngine;

namespace FoundryMods.Shared.Game;

/// <summary>
/// Adds a page to the help of the game, which is called info database in its code. Has to run in a postfix of
/// <c>TweakManager.loadTweaks</c>: the templates exist then, but the game has not processed them yet.
/// </summary>
internal static class HelpPage
{
    /// <summary>"General", where the game explains its drones and blueprints.</summary>
    public const string Category = "_base_general";

    /// <summary>A page that every player can see right away. It does not count as unread.</summary>
    /// <param name="identifier">Savegames contain its hash, so never change it after a release.</param>
    public static void Add(string identifier, string title, IEnumerable<(string Header, string Text)> sections)
    {
        if (TryCreate(identifier, title, sections, out InfoDatabaseTemplate page))
        {
            page.isUnlockedByDefault = true;
            page.isReadByDefault = true;
            AssetManager.registerAsset(page, enableAssetOverwriting: false);
        }
    }

    /// <summary>
    /// A page that a research unlocks, with a notification. The research has to be registered already, because the game
    /// logs an error for an unknown one.
    /// </summary>
    /// <param name="iconPage">A page of the game whose icon the notification shows.</param>
    /// <inheritdoc cref="Add"/>
    public static void AddForResearch(string identifier, string title, IEnumerable<(string Header, string Text)> sections,
        string research, string notification, string iconPage)
    {
        if (!TryCreate(identifier, title, sections, out InfoDatabaseTemplate page))
        {
            return;
        }

        page.unlockTriggers =
        [
            new InfoDatabaseTemplate.InfoDbUnlockCondition
            {
                unlockType = InfoDatabaseTemplate.InfoPageUnlockType.Research,
                unlockData_str01 = research,
            },
        ];
        if (AssetManager.tryGetAsset(iconPage, out InfoDatabaseTemplate other) && other.notificationIcon != null)
        {
            page.showNotificationOnUnlock = true;
            page.notificationHeader = title;
            page.notificationContent = notification;
            page.notificationIcon = other.notificationIcon;
        }

        AssetManager.registerAsset(page, enableAssetOverwriting: false);
    }

    private static bool TryCreate(string identifier, string title, IEnumerable<(string Header, string Text)> sections,
        out InfoDatabaseTemplate page)
    {
        page = null;

        // The game logs an error for both, and sends it to its developers.
        if (!AssetManager.tryGetAsset(Category, out InfoDatabaseCategoryTemplate _)
            || AssetManager.tryGetAsset(identifier, out InfoDatabaseTemplate _))
        {
            ModLog.Warning("The help page '" + identifier + "' was not added: its category is missing, or it already exists.");
            return false;
        }

        page = ScriptableObject.CreateInstance<InfoDatabaseTemplate>();
        page.identifier = identifier;
        page.name = title;
        page.category_identifier = Category;
        page.sidebarButtonText = title;
        page.infoPageType = InfoDatabaseTemplate.InfoPageType.Global;
        page.paragraphs = [.. sections.SelectMany(section => new[]
        {
            new InfoDatabaseTemplate.InfoDbParagraph
            {
                paragraphType = InfoDatabaseTemplate.InfoDbParagraph.ParagraphType.Header,
                header = section.Header,
            },
            new InfoDatabaseTemplate.InfoDbParagraph
            {
                paragraphType = InfoDatabaseTemplate.InfoDbParagraph.ParagraphType.Text,
                text = section.Text,
            },
        })];
        return true;
    }
}

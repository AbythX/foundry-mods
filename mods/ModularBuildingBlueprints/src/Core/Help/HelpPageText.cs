using System.Collections.Generic;

namespace ModularBuildingBlueprints.Core.Help;

/// <summary>The page in the help of the game.</summary>
internal static class HelpPageText
{
    public const string Title = "Modular Building Blueprints";

    public static readonly IReadOnlyList<(string Header, string Text)> Sections =
    [
        (Title,
            "The blueprint tool can copy modular buildings, such as blast furnaces, together with their modules."),
        ("How to use",
            "Select the building with the blueprint tool, alone or together with everything around it. Copy and paste as usual.\n\n"
            + "When your drones have built the base, the construction of the modules starts on its own. Deliver the materials as "
            + "usual."),
        ("Good to know",
            "The preview only shows and reserves the space of the base. Leave room for the modules, otherwise their construction "
            + "does not start.\n\n"
            + "Modules that are not researched yet are not built. Configure the building by hand in this case.\n\n"
            + "The operating mode of a blast furnace is not copied."),
    ];
}

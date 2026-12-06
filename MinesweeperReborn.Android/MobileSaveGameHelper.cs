using System.IO;

namespace MinesweeperReborn;

internal static class MobileSaveGameHelper
{
    public static bool IsThereAnySavedGame()
    {
        Directory.CreateDirectory(AppSettings.SaveFolder);
        return Directory.GetFiles(AppSettings.SaveFolder, "*.mine").Length > 0;
    }

    public static void DeleteSave() => File.Delete(AppSettings.SaveFileOnExit);
}

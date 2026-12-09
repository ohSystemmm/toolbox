namespace Toolbox.Core
{
    public static class AppPaths
    {
        public static string AppDataDirectory
        {
            get
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string dir = Path.Combine(localAppData, "Toolbox");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string DefaultDownloadsDirectory
        {
            get
            {
                string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string downloads = Path.Combine(userProfile, "Downloads", "Toolbox");
                Directory.CreateDirectory(downloads);
                return downloads;
            }
        }

        public static string SanitizeFileName(string name, string fallback = "untitled")
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return fallback;
            }

            char[] invalidChars = Path.GetInvalidFileNameChars();
            string cleaned = new string(name.Select(ch => invalidChars.Contains(ch) ? '_' : ch).ToArray());
            cleaned = cleaned.Trim().TrimEnd('.');

            return string.IsNullOrWhiteSpace(cleaned) ? fallback : cleaned;
        }
    }
}
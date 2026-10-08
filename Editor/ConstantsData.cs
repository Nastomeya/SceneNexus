namespace JCTool.SceneNexus
{
    public static class ConstantsData
    {
        public const string DEFAULT_PACKAGE_NAME = "com.jctool.scenenexus";

        private const string MENU_PATH = "Tools/JCTool/Scene Nexus/";
        public const string OPEN_SN_MENU_PATH = MENU_PATH + "Open Scene Nexus %#o";
        public const string OLD_VERSION_MENU_PATH = MENU_PATH + "Check for Old Version in Assets";
        // Old installation path (v1.0.x).
        // Only the SceneNexus folder is moved/deleted; the parent Assets/JCTool folder is only removed if left completely empty.
        public const string LEGACY_ROOT = "Assets/JCTool/SceneNexus";
        public const string LOG_PREFIX = "[SceneNexus]";
    }
}

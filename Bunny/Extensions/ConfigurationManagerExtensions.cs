namespace BunnySrv.Extensions {
    public static class ConfigurationManagerExtensions {
        public static T Get<T>(this ConfigurationManager manager, string sectionPath, bool sectionRequired = true, T fallbackValue = default!) {
            if(sectionRequired) {
                return manager.GetRequiredSection(sectionPath).Get<T>()!;
            } else {
                IConfigurationSection? section = manager.GetSection(sectionPath);
                if(section != null) {
                    return section.Get<T>()!;
                } else {
                    return fallbackValue;
                }
            }
        }
    }
}
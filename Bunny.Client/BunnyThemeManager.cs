 using System;
using System.Windows;

namespace Bunny {
    public enum BunnyTheme {
        Light, Dark
    }

    public static class BunnyThemeManager {

        private static readonly ResourceDictionary LightThemeDictionary = new() {
            Source = new Uri("/Bunny;component/Resources/BunnyThemeResources.xaml", UriKind.RelativeOrAbsolute)
        };

        private static readonly ResourceDictionary DarkThemeDictionary = new() {
            Source = new Uri("/Bunny;component/Resources/BunnyDarkThemeResources.xaml", UriKind.RelativeOrAbsolute)
        };

        private static readonly ResourceDictionary LiveResourceDictionary = [];

        private static BunnyTheme _CurrentTheme = BunnyTheme.Light;
        public static BunnyTheme CurrentTheme {
            get { return _CurrentTheme; }
            set {
                SetAppTheme(Application.Current, value);
            }
        }

        private static void MergeIntoLiveThemeResources(ResourceDictionary targetResources) {
            foreach(object? key in targetResources.Keys) {
                if(key == null) {
                    continue;
                }

                if(LiveResourceDictionary.Contains(key)) {
                    LiveResourceDictionary[key] = targetResources[key];
                } else {
                    LiveResourceDictionary.Add(key, targetResources[key]);
                }
            }
        }
        
        private static bool RemoveAppResourceDictionaryBySource(Uri source) {
            Uri baseUri = new("pack://application:,,,/");
            Uri absoluteSourceUri = new(baseUri, source);

            foreach(ResourceDictionary resourceDictionary in Application.Current.Resources.MergedDictionaries.ToList()) {
                Uri absoluteResourceUri = new(baseUri, resourceDictionary.Source);
                if(Uri.Compare(absoluteSourceUri, absoluteResourceUri, UriComponents.AbsoluteUri, UriFormat.SafeUnescaped, StringComparison.OrdinalIgnoreCase) == 0) {
                    Application.Current.Resources.MergedDictionaries.Remove(resourceDictionary);
                    return true;
                }
            }

            return false;
        }

        public static void SetAppTheme(this Application app, BunnyTheme theme) {
            switch(theme) {
                case BunnyTheme.Light:
                    MergeIntoLiveThemeResources(LightThemeDictionary);
                    break;

                case BunnyTheme.Dark:
                    MergeIntoLiveThemeResources(DarkThemeDictionary);
                    break;
            };

            _CurrentTheme = theme;

            // Only for design time
            RemoveAppResourceDictionaryBySource(LightThemeDictionary.Source);
            RemoveAppResourceDictionaryBySource(DarkThemeDictionary.Source);

            if(!app.Resources.MergedDictionaries.Contains(LiveResourceDictionary)) {
                app.Resources.MergedDictionaries.Add(LiveResourceDictionary);
            }
        }
    }
}
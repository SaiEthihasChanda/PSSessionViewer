using Android.App;
using Android.Content.PM;
using Android.OS;

namespace PSSessionViewer
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            
            // Force light mode on Android
            if (Build.VERSION.SdkInt >= BuildVersionCodes.S)
            {
                // Android 12+ (API 31+)
                Window?.InsetsController?.SetSystemBarsAppearance(
                    (int)Android.Views.WindowInsetsControllerAppearance.LightStatusBars,
                    (int)Android.Views.WindowInsetsControllerAppearance.LightStatusBars);
            }
            else if (Build.VERSION.SdkInt >= BuildVersionCodes.R)
            {
                // Android 11 (API 30)
                Window?.InsetsController?.SetSystemBarsAppearance(
                    (int)Android.Views.WindowInsetsControllerAppearance.LightStatusBars,
                    (int)Android.Views.WindowInsetsControllerAppearance.LightStatusBars);
            }
#pragma warning disable CA1416
            else if (Build.VERSION.SdkInt >= BuildVersionCodes.M)
            {
                // Android 6.0+ (API 23+)
                if (Window != null)
                {
                    Window.DecorView.SystemUiVisibility = (Android.Views.StatusBarVisibility)
                        Android.Views.SystemUiFlags.LightStatusBar;
                }
            }
#pragma warning restore CA1416
        }
    }
}


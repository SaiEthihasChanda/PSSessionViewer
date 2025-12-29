namespace PSSessionViewer
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            
            // Force light mode app-wide
            UserAppTheme = AppTheme.Light;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }
    }
}
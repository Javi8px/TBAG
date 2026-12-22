using System.Threading;
using Microsoft.UI.Xaml;

namespace TBAG;

public partial class App : Application
{
    private Mutex? _singleInstance;
    private TbagController? _controller;

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _singleInstance = new Mutex(initiallyOwned: true, @"Local\TBAG.SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            _singleInstance.Dispose();
            _singleInstance = null;
            Exit();
            return;
        }

        _controller = new TbagController();
        _controller.Start();
        if (Environment.GetCommandLineArgs().Contains("--settings")) _controller.ShowSettings();
    }
}

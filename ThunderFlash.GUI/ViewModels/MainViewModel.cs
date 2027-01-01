using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input; 
using Avalonia;
using Avalonia.Threading;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Platform.Storage;


namespace ThunderFlash.GUI.ViewModels;


public partial class MainViewModel : ViewModelBase
{
	
	//For Linux file-dialog
	[DllImport("libc", SetLastError = true)]
	private static extern long getxattr(string path, string name, byte[] value, ulong size);
	
	//Timer for auto-refreshing list of avaible devices
	private DispatcherTimer? timer;
	
    public ObservableCollection<ThunderFlash.Core.Device> avaibleDevices { get; } = new();
	
	[ObservableProperty]
	private ThunderFlash.Core.Device? _selectedDevice;
	
	[ObservableProperty]
	private string? _imagePath;
	[ObservableProperty]
	private string? _imagePathName;
	
	//FLashing process
	[ObservableProperty]
	private bool isFlashing = false;
	private CancellationTokenSource? cancelTokenSource;
	
	
	
	
	
	
	public MainViewModel()
	{
		updateAvaibleDevices();
		
		//Update every 3 seconds
		timer = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(3)
		};
		
		timer.Tick += (sender, e) => updateAvaibleDevices();
		
		timer.Start();
		
	}
	
	
	public void updateAvaibleDevices()
	{
		if (IsFlashing)
		{
			return;
		}
		
		ThunderFlash.Core.Device? oldSelectedDevice = SelectedDevice;
		List<ThunderFlash.Core.Device> currentAvaibleDevices = ThunderFlash.Core.DeviceTools.listDevices();
		
		avaibleDevices.Clear();
		
		if (!avaibleDevices.SequenceEqual(currentAvaibleDevices)) {
			foreach (var device in currentAvaibleDevices)
			{
				avaibleDevices.Add(device);
			}
			//Save user selection
			if (oldSelectedDevice != null && avaibleDevices.Contains(oldSelectedDevice)) {
				SelectedDevice = oldSelectedDevice;
			}
		}
	}
	
	
	public static FilePickerFileType DeviceImages { get; } = new("Device Images")
	{
		Patterns = ThunderFlash.Core.ImageStream.SUPPORTED_FORMATS
	};
	

	
	public async Task chooseImagePathFromDisc()
	{
		if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
		{
			string? filePath = null;
			
			var toplevel = desktop.MainWindow;
			if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
			{
			
				
				var files = await toplevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
				{
					Title = "ThunderFlash - choose image path",
					AllowMultiple = false,
					FileTypeFilter = new[] {DeviceImages}
				});
				
				if (files != null && files.Count >= 1)
				{
					filePath = files[0].TryGetLocalPath() ?? files[0].Path.LocalPath;
				}
			}
			else
			{
				var fileDialog = new ThunderFlash.GUI.Views.FileDialog(ThunderFlash.Core.ImageStream.SUPPORTED_FORMATS);
				filePath =  await fileDialog.ShowDialog<string?>(toplevel);
			}
			
			if (filePath == null)
			{
				return;
			}
			
			ImagePath = filePath;
			ImagePathName = Path.GetFileName(ImagePath);
		}
		
	}
	
	public async Task chooseImagePathFromWeb()
	{
		if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
		{
			var toplevel = desktop.MainWindow;
			
			var urlDialog = new ThunderFlash.GUI.Views.InputDialog("Type device image URL", ThunderFlash.Core.WebImage.IsUrlValid);
			string? urlPath =  await urlDialog.ShowDialog<string?>(toplevel);
			
			if (urlPath != null)
			{
				ImagePath = urlPath;
				ImagePathName = Path.GetFileName(ImagePath);
			}
			
		}
		
	}
	
	
	
	public async Task flash()
	{
		if (ImagePath==null || SelectedDevice.Path==null)
		{
			return;
		}
		
		if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
			var toplevel = desktop.MainWindow;
			
			var warningDialog = new ThunderFlash.GUI.Views.InfoWarnErrDialog(Views.DialogType.Warning, "All device data will be lost. Continue?");
			var warningResult = await warningDialog.ShowDialog<Views.DialogButtonResult>(toplevel);
			if (warningResult != Views.DialogButtonResult.OK)
			{
				return;
			}
			
			IsFlashing = true;
		
			var flashingDialog = new ThunderFlash.GUI.Views.FlashingDialog(this);
			flashingDialog.Show(toplevel);
		
			
			IProgress<(int percent, string operation)> progressHandler = new Progress<(int percent, string operation)>(info =>
			{
				flashingDialog.update(info.operation, info.percent);
			});
			
			cancelTokenSource = new CancellationTokenSource();
			
			var flasher = new Models.Flasher();
			
			ThunderFlash.Core.UserDataManager.Instance.GetPassword = this.GetPassword;
			ThunderFlash.Core.UserDataManager.Instance.GetWarning = this.GetWarning;
			ThunderFlash.Core.UserDataManager.Instance.GetText = this.GetText;
			ThunderFlash.Core.UserDataManager.Instance.GetPasswordAsync = this.GetPasswordAsync;
			ThunderFlash.Core.UserDataManager.Instance.GetWarningAsync = this.GetWarningAsync;
			ThunderFlash.Core.UserDataManager.Instance.GetTextAsync = this.GetTextAsync;
			
			(bool error, string errMsg) result = await flasher.flashImageToDevice(ImagePath, SelectedDevice, progressHandler, cancelTokenSource.Token);
			
			var error = result.error;
			var errMsg = result.errMsg;
			

			if (flashingDialog.IsVisible)
            {
                flashingDialog.Close();
            }
			
			var errorDialog = new ThunderFlash.GUI.Views.InfoWarnErrDialog((error ? Views.DialogType.Error : Views.DialogType.Success), errMsg);
			await errorDialog.ShowDialog<Views.DialogButtonResult>(toplevel);
			
			
			cancelTokenSource.Dispose();
			cancelTokenSource = null;
			
			IsFlashing = false;
		}
	}
	
		
	public void CancelFlashing()
	{
		cancelTokenSource.Cancel();
	}
	
	
	public async Task<string?> GetTextAsync(string? text=null)
	{
		if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
			var toplevel = desktop.MainWindow;
			var textDialog = new ThunderFlash.GUI.Views.InputDialog(text, null);
			return await textDialog.ShowDialog<string?>(toplevel);
		}
		return null;
	}
	
	public string? GetText(string? text=null)
	{
		return Dispatcher.UIThread.InvokeAsync(async() => await GetTextAsync(text)).GetAwaiter().GetResult();
	}
	
	public async Task<string?> GetPasswordAsync(string? text = null)
	{
		if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
			var toplevel = desktop.MainWindow;
			var passwordDialog = new ThunderFlash.GUI.Views.PasswordDialog(text);
			return await passwordDialog.ShowDialog<string?>(toplevel);
		}
		return null;
	}
	
	public string? GetPassword(string? text=null)
	{
		return Dispatcher.UIThread.InvokeAsync(async() => await GetPasswordAsync(text)).GetAwaiter().GetResult();
	}
	
	public async Task<bool> GetWarningAsync(string text)
	{
		if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
			var toplevel = desktop.MainWindow;
			var warningDialog = new ThunderFlash.GUI.Views.InfoWarnErrDialog(Views.DialogType.Warning, text);
			var result =  await warningDialog.ShowDialog<Views.DialogButtonResult>(toplevel);
			return (result==Views.DialogButtonResult.OK);
		}
		return false;
	}
	
	public bool GetWarning(string text=null)
	{
		return Dispatcher.UIThread.InvokeAsync(async() => await GetWarningAsync(text)).GetAwaiter().GetResult();
	}
	
	
}

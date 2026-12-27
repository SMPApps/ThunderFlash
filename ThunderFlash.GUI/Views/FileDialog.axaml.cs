using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input;
using Avalonia.Media;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.IO.Enumeration;
using System.Runtime.InteropServices;

namespace ThunderFlash.GUI.Views;

public class FileDialogItem
{
	
	private static readonly StreamGeometry FolderIcon = StreamGeometry.Parse(
        "M10,4H4C2.89,4 2,4.89 2,6V18A2,2 0 0,0 4,20H20A2,2 0 0,0 22,18V8C22,6.89 21.1,6 20,6H12L10,4Z");
        
    private static readonly StreamGeometry DiscIcon = StreamGeometry.Parse(
        "M12,2A10,10 0 0,0 2,12A10,10 0 0,0 12,22A10,10 0 0,0 22,12A10,10 0 0,0 12,2M12,9A3,3 0 0,1 15,12A3,3 0 0,1 12,15A3,3 0 0,1 9,12A3,3 0 0,1 12,9Z");
        
    private static readonly StreamGeometry ArchiveIcon = StreamGeometry.Parse(
        "M14,17H12V15H10V13H12V15H14M14,9H12V11H14V13H12V11H10V9H12V7H10V5H12V7H14M19,3H5C3.89,3 3,3.89 3,5V19A2,2 0 0,0 5,21H19A2,2 0 0,0 21,19V5C21,3.89 20.1,3 19,3Z");
		
	private static readonly StreamGeometry FileIcon = StreamGeometry.Parse("M12.25 4C9.90279 4 8 5.90279 8 8.25V39.75C8 42.0972 9.90279 44 12.25 44H35.75C38.0972 44 40 42.0972 40 39.75V18.4142C40 17.8175 39.7629 17.2452 39.341 16.8232L27.1768 4.65901C26.7548 4.23705 26.1825 4 25.5858 4H12.25ZM10.5 8.25C10.5 7.2835 11.2835 6.5 12.25 6.5H24V15.25C24 17.3211 25.6789 19 27.75 19H37.5V39.75C37.5 40.7165 36.7165 41.5 35.75 41.5H12.25C11.2835 41.5 10.5 40.7165 10.5 39.75V8.25ZM35.4822 16.5H27.75C27.0596 16.5 26.5 15.9404 26.5 15.25V7.51777L35.4822 16.5Z");
	
	
	public string Name { get; set; } = "";
	public string FullPath { get; set; } = "";
	public string Size { get; set; } = "";
	public StreamGeometry Icon { get; set; } = FileIcon;
	public bool IsDir { get; set; } = false;
	
	public FileDialogItem(string path, long? size=null, bool isDir=false)
	{
		this.FullPath = path;
		this.Name = Path.GetFileName(path);
		if (path=="/")
		{
			this.Name = "/";
		}
		if (size!=null)
		{
			this.Size = (size/1024).ToString() + " KB";
		}
		
		this.IsDir = isDir;
		
		if (isDir)
		{
			this.Icon = FolderIcon;
		}
		else
		{
			string ext = Path.GetExtension(path).ToLowerInvariant();
			if (ext is ".7z" or ".zip" or ".gz" or ".xz" or ".tar" or ".rar")
			{
				this.Icon = ArchiveIcon;
			}
			else if (ext is ".iso" or ".img" or ".esd")
			{
				this.Icon = DiscIcon;
			}
			else
			{
				this.Icon = FileIcon;
			}
		}
	}
	
}


public partial class FileDialog : Window
{
	
	private string CurrentPath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
	private string[]? FilterTypes = null;
	
	public FileDialog()
	{
		InitializeComponent();
	}
	
	public FileDialog(string[]? filterTypes = null)
    {
        InitializeComponent();
		
		this.FilterTypes = filterTypes;
		
		LoadPlaces();
		SetCurrentPath(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));

	}
	
	private void LoadPlaces()
	{
		var places = new List<FileDialogItem>();
		if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
		{
			places.Add(new FileDialogItem("/"));
		}
		
		places.Add(new FileDialogItem(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), null, true));
		places.Add(new FileDialogItem(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), null, true));
		
		PlacesList.ItemsSource = places;
	}
	
	private void LoadFiles(string path)
	{
		var files = new List<FileDialogItem>();
		
		string [] sdirs = new string[] {};
		try
		{
			sdirs = Directory.GetDirectories(path);
		}
		catch
		{
		}
		foreach (var dir in sdirs)
		{
			files.Add(new FileDialogItem(dir, null, true));
		}
		
		string [] sfiles = new string[] {};
		try
		{
			sfiles = Directory.GetFiles(path);
		}
		catch
		{
		}
		foreach (var file in sfiles)
		{
			if (this.FilterTypes != null)
			{
				if (this.FilterTypes.Any(pattern => FileSystemName.MatchesSimpleExpression(pattern, Path.GetFileName(file), ignoreCase: true))==false)
				{
					continue;
				}
			}
			
			long? size=null;
			try
			{
				size = new FileInfo(file).Length;
			}
			catch
			{
			}
			files.Add(new FileDialogItem(file, size, false));
		}
		
		
		FilesList.ItemsSource = files;
	}
	
	private void SetCurrentPath(string path)
	{
		this.CurrentPath = path;
		PathTextBox.Text = path;
		LoadFiles(path);
	}
	
	
	public void OnRefresh(object sender, RoutedEventArgs args)
	{
		LoadPlaces();
		SetCurrentPath(this.CurrentPath);
	}
	
	public void OnUp(object sender, RoutedEventArgs args)
	{
		string parentPath = this.CurrentPath;
		try
		{
			parentPath = Directory.GetParent(this.CurrentPath).FullName;
		}
		catch
		{
		}
		if (parentPath != null && parentPath != "")
		{
			SetCurrentPath(parentPath);
		}
	}
	
	public void OnPathTextBoxKeyDown(object? sender, KeyEventArgs e)
	{
		if (e.Key == Key.Enter)
		{
			SetCurrentPath(PathTextBox.Text);
		}
	}
	
	public void OnPlaceClicked(object? sender, TappedEventArgs e)
	{
		if (PlacesList.SelectedItem is FileDialogItem item)
		{
			SetCurrentPath(item.FullPath);
		}
	}
	
	public void OnFileDoubleClicked(object? sender, TappedEventArgs e)
	{
		if (FilesList.SelectedItem is FileDialogItem item)
		{
			if (item.IsDir)
			{
				SetCurrentPath(item.FullPath);
			}
			else
			{
				Close(item.FullPath);
			}
		}
	}
	
	public void OnOK(object? sender, RoutedEventArgs e)
	{
		if (FilesList.SelectedItem is FileDialogItem item)
		{
			Close(item.FullPath);
		}
	}
	
	public void OnCancel(object? sender, RoutedEventArgs e)
	{
		Close(null);
	}

}
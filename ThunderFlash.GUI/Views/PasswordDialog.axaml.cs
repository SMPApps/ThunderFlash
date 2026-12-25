using System.Security.Cryptography;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.Interactivity;

namespace ThunderFlash.GUI.Views;

public partial class PasswordDialog : Window
{
	
	public PasswordDialog()
    {
        InitializeComponent();
    }
	
    public PasswordDialog(string text="")
    {
        InitializeComponent();
		if (text!=null) 
		{
			TextLabel.Text = text;
		}
    }
	
	
	public void OnOK(object sender, RoutedEventArgs args)
	{
		Close(PasswordInput.Text);
		PasswordInput.Text = "";
	}
	
	public void OnCancel(object sender, RoutedEventArgs args)
	{
		Close(null);
		PasswordInput.Text = "";
	}
		

}
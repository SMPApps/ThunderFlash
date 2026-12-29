using System;
using System.Security.Cryptography;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.Interactivity;
using Avalonia.Input;

namespace ThunderFlash.GUI.Views;

public partial class InputDialog : Window
{
	
	private Func<string, bool>? ValidatorFunc = null;
	
	public InputDialog()
    {
        InitializeComponent();
    }
	
    public InputDialog(string message="", Func<string?, bool>? validatorFunc=null)
    {
        InitializeComponent();
		
		if (message!=null) 
		{
			Message.Text = message;
		}
		
		this.ValidatorFunc = validatorFunc;
    }
	
	
	public void OnTextInputTextChanged(object? sender, TextChangedEventArgs e)
	{
		if (this.ValidatorFunc != null)
		{
			if (this.ValidatorFunc(TextInput.Text)==false)
			{
				Validator.Text = "Text is invalid";
			}
			else
			{
				Validator.Text = "";
			}
		}
	}
	
	
	public void OnOK(object sender, RoutedEventArgs args)
	{
		Close(TextInput.Text);
		TextInput.Text = "";
	}
	
	public void OnCancel(object sender, RoutedEventArgs args)
	{
		Close(null);
		TextInput.Text = "";
	}
		

}
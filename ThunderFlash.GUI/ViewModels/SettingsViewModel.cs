using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia;
using Avalonia.Styling;


namespace ThunderFlash.GUI.ViewModels;


public partial class SettingItemViewModel : ObservableObject
{
    private readonly object _settingsInstance;
    private readonly PropertyInfo _property;

    public string Name { get; }
    public bool IsBool => _property.PropertyType == typeof(bool);
    public bool IsString => _property.PropertyType == typeof(string);
    public bool IsInt => _property.PropertyType == typeof(int);

    [ObservableProperty]
    private object? _value;

    public SettingItemViewModel(object settingsInstance, PropertyInfo property)
    {
        _settingsInstance = settingsInstance;
        _property = property;
        
        var displayAttr = property.GetCustomAttribute<DisplayAttribute>();
		Name = displayAttr?.Name ?? property.Name;
        Value = property.GetValue(settingsInstance);
    }

    public void Apply()
    {
        if (Value != null)
        {
            var convertedValue = Convert.ChangeType(Value, _property.PropertyType);
            _property.SetValue(_settingsInstance, convertedValue);
        }
    }
}



public class SettingGroupViewModel
{
    public string GroupName { get; }
    public ObservableCollection<SettingItemViewModel> Items { get; }

    public SettingGroupViewModel(string groupName, IEnumerable<SettingItemViewModel> items)
    {
        GroupName = groupName;
        Items = new ObservableCollection<SettingItemViewModel>(items);
    }
}


public partial class SettingsViewModel : ViewModelBase
{
	
	private ThunderFlash.Core.Settings SettingsCopy = ThunderFlash.Core.SettingsManager.Instance.Settings.Copy();
	
	public ObservableCollection<SettingGroupViewModel>  SettingsGroups { get; }  = new();
	
	public event Action? CloseRequested;
	
	public SettingsViewModel()
    {
		
        var properties = this.SettingsCopy.GetType()
			.GetProperties(BindingFlags.Public | BindingFlags.Instance)
			.Where(p => p.CanWrite);

        var groupedProps = properties.GroupBy(p => p.GetCustomAttribute<DisplayAttribute>()?.GroupName ?? "Other");

        foreach (var group in groupedProps)
        {
            var items = group.Select(prop => new SettingItemViewModel(this.SettingsCopy, prop));
            this.SettingsGroups.Add(new SettingGroupViewModel(group.Key, items));
        }
		
    }
	
	public void Save()
	{
		foreach (var settingGroup in SettingsGroups)
		{
			foreach (var item in settingGroup.Items)
			{
				item.Apply();
			}
		}
		
		ThunderFlash.Core.SettingsManager.Instance.setSettings(this.SettingsCopy);
		ThunderFlash.Core.SettingsManager.Instance.saveSettings();
		
		Application.Current.RequestedThemeVariant = 
            ThunderFlash.Core.SettingsManager.Instance.Settings.darkMode == false 
                ? ThemeVariant.Light 
                : ThemeVariant.Dark;
				
		CloseRequested?.Invoke();
	}
	
	
	public void Cancel()
	{
		CloseRequested?.Invoke();
	}
	
}

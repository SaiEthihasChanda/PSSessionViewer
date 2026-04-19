using System.Reflection;

namespace EmStatDeviceViewer;

public partial class MainPage : ContentPage
{
	private List<dynamic> _availableDevices = new();
	private dynamic? _selectedDevice = null;
	private Type? _devicesType = null;
	private MethodInfo? _getDevicesMethod = null;

	public MainPage()
	{
		InitializeComponent();
		SetupDeviceSelection();
		DiscoverSDKTypes();
	}

	private void DiscoverSDKTypes()
	{
		try
		{
			Console.WriteLine("=== SDK Type Discovery ===");
			
			// Get the PalmSens.Core.Simplified assembly
			var palmSensAssembly = AppDomain.CurrentDomain.GetAssemblies()
				.FirstOrDefault(a => a.GetName().Name == "PalmSens.Core.Simplified");

			if (palmSensAssembly != null)
			{
				Console.WriteLine($"? Found PalmSens.Core.Simplified assembly: {palmSensAssembly.FullName}");
				var types = palmSensAssembly.GetTypes();
				Console.WriteLine($"  Total types: {types.Length}");

				// Log all types
				foreach (var type in types.OrderBy(t => t.FullName))
				{
					Console.WriteLine($"    - {type.FullName}");
				}

				// Find the devices type/class
				_devicesType = types.FirstOrDefault(t => 
					t.Name == "EmStatDevices" || 
					t.Name == "DeviceManager" ||
					(t.Name.Contains("Device") && t.Name.Contains("Manager")));

				if (_devicesType != null)
				{
					Console.WriteLine($"? Found device manager type: {_devicesType.FullName}");
					
					// Find the GetEmStatDevices method
					_getDevicesMethod = _devicesType.GetMethod("GetEmStatDevices",
						BindingFlags.Static | BindingFlags.Public);

					if (_getDevicesMethod == null)
					{
						// Try alternative methods
						var methods = _devicesType.GetMethods(BindingFlags.Static | BindingFlags.Public);
						Console.WriteLine($"  Available static methods: {string.Join(", ", methods.Select(m => m.Name))}");
						
						_getDevicesMethod = methods.FirstOrDefault(m => 
							m.Name.Contains("Get", StringComparison.OrdinalIgnoreCase) &&
							m.ReturnType.IsArray);
					}

					if (_getDevicesMethod != null)
					{
						Console.WriteLine($"? Found scan method: {_getDevicesMethod.Name}");
					}
					else
					{
						Console.WriteLine("? No compatible GetEmStatDevices method found");
					}
				}
				else
				{
					Console.WriteLine("? Device manager type not found");
				}
			}
			else
			{
				Console.WriteLine("? PalmSens.Core.Simplified assembly not loaded");
				Console.WriteLine("  Loaded assemblies:");
				foreach (var asm in AppDomain.CurrentDomain.GetAssemblies()
					.Where(a => a.GetName().Name.Contains("PalmSens", StringComparison.OrdinalIgnoreCase)))
				{
					Console.WriteLine($"    - {asm.GetName().Name}");
				}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine($"? Error discovering SDK types: {ex.Message}");
			Console.WriteLine($"  Stack trace: {ex.StackTrace}");
		}
	}

	private void SetupDeviceSelection()
	{
		DevicesCollectionView.SelectionChanged += async (sender, e) =>
		{
			if (e.CurrentSelection.Count > 0)
			{
				var selectedItem = e.CurrentSelection.FirstOrDefault();
				if (selectedItem != null)
				{
					_selectedDevice = selectedItem;
					await DisplayDeviceInfo(_selectedDevice);
				}
			}
		};
	}

	private async void OnScanDevicesClicked(object sender, EventArgs e)
	{
		try
		{
			StatusLabel.Text = "Scanning for devices...";
			ScanButton.IsEnabled = false;

			_availableDevices.Clear();
			DevicesCollectionView.ItemsSource = null;
			NoDevicesLabel.IsVisible = true;

			if (_getDevicesMethod == null)
			{
				StatusLabel.Text = "SDK not ready";
				await DisplayAlert("SDK Error", "The PalmSens SDK scanning method was not found. Check the console for details.", "OK");
				return;
			}

			try
			{
				Console.WriteLine("Calling GetEmStatDevices()...");
				var devices = _getDevicesMethod.Invoke(null, null) as Array;

				Console.WriteLine($"Returned: {devices?.Length ?? 0} device(s)");

				if (devices != null && devices.Length > 0)
				{
					foreach (var device in devices)
					{
						_availableDevices.Add(device);
						var devName = device?.GetType().GetProperty("DeviceName")?.GetValue(device) ?? "Unknown";
						var serial = device?.GetType().GetProperty("SerialNumber")?.GetValue(device) ?? "N/A";
						Console.WriteLine($"  Device: {devName} ({serial})");
					}

					var deviceList = _availableDevices.Select(d => 
					{
						var name = d.GetType().GetProperty("DeviceName")?.GetValue(d) ?? "Unknown";
						var serial = d.GetType().GetProperty("SerialNumber")?.GetValue(d) ?? "N/A";
						return $"{name} - {serial}";
					}).ToList();
					
					DevicesCollectionView.ItemsSource = deviceList;
					NoDevicesLabel.IsVisible = false;
					StatusLabel.Text = $"Found {_availableDevices.Count} device(s)";

					await DisplayAlert("Scan Result", $"Found {_availableDevices.Count} EmStat device(s)!", "OK");
				}
				else
				{
					StatusLabel.Text = "No devices found";
					NoDevicesLabel.IsVisible = true;
					await DisplayAlert("Scan Result", 
						"No EmStat devices detected.\n\nMake sure:\n• Device is connected via USB\n• Drivers are installed\n• Device is powered on", 
						"OK");
				}
			}
			catch (Exception sdkEx)
			{
				StatusLabel.Text = $"Scan failed";
				Console.WriteLine($"Exception during scan: {sdkEx}");
				await DisplayAlert("Scan Error", $"Failed to scan for devices:\n\n{sdkEx.Message}", "OK");
			}
		}
		catch (Exception ex)
		{
			StatusLabel.Text = $"Error";
			Console.WriteLine($"General exception: {ex}");
			await DisplayAlert("Error", $"Unexpected error: {ex.Message}", "OK");
		}
		finally
		{
			ScanButton.IsEnabled = true;
		}
	}

	private async Task DisplayDeviceInfo(dynamic device)
	{
		try
		{
			StatusLabel.Text = "Loading device information...";

			var deviceType = device.GetType();
			SerialNumberLabel.Text = deviceType.GetProperty("SerialNumber")?.GetValue(device)?.ToString() ?? "N/A";
			DeviceNameLabel.Text = deviceType.GetProperty("DeviceName")?.GetValue(device)?.ToString() ?? "N/A";
			DeviceTypeLabel.Text = deviceType.GetProperty("DeviceType")?.GetValue(device)?.ToString() ?? "N/A";
			FirmwareVersionLabel.Text = deviceType.GetProperty("FirmwareVersion")?.GetValue(device)?.ToString() ?? "N/A";
			HardwareVersionLabel.Text = deviceType.GetProperty("HardwareVersion")?.GetValue(device)?.ToString() ?? "N/A";

			CapabilitiesContainer.Clear();

			try
			{
				var capsProp = deviceType.GetProperty("Capabilities");
				var capabilities = capsProp?.GetValue(device) as string;
				
				if (!string.IsNullOrEmpty(capabilities))
				{
					var capList = capabilities.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
						.Select(c => c.Trim())
						.ToList();
					
					foreach (var cap in capList)
					{
						var capLabel = new Label
						{
							Text = $"• {cap}",
							FontSize = 12,
							TextColor = Colors.Black
						};
						CapabilitiesContainer.Add(capLabel);
					}
				}
				else
				{
					var noCapsLabel = new Label
					{
						Text = "Capabilities not available",
						FontSize = 12,
						TextColor = Colors.Gray
					};
					CapabilitiesContainer.Add(noCapsLabel);
				}
			}
			catch (Exception capEx)
			{
				Console.WriteLine($"Capabilities error: {capEx.Message}");
			}

			StatusLabel.Text = $"Device ready";
		}
		catch (Exception ex)
		{
			StatusLabel.Text = $"Error loading info";
			Console.WriteLine($"DisplayDeviceInfo Exception: {ex}");
		}
	}

	private void OnClearClicked(object sender, EventArgs e)
	{
		SerialNumberLabel.Text = "N/A";
		DeviceTypeLabel.Text = "N/A";
		FirmwareVersionLabel.Text = "N/A";
		HardwareVersionLabel.Text = "N/A";
		DeviceNameLabel.Text = "N/A";
		CapabilitiesContainer.Clear();
		StatusLabel.Text = "Ready to scan";
		_selectedDevice = null;
		DevicesCollectionView.SelectedItem = null;
	}

	private async void OnRefreshClicked(object sender, EventArgs e)
	{
		if (_selectedDevice != null)
		{
			await DisplayDeviceInfo(_selectedDevice);
		}
	}
}

using System;
using System.Globalization;
using System.Net;
using System.Windows;

namespace ThermalCanvas;

public partial class AddDirectIpDialog : Window
{
    public string? IpAddress { get; private set; }
    public int Port { get; private set; }

    public AddDirectIpDialog(string? initialIp = null, int initialPort = 9100, bool isEdit = false)
    {
        InitializeComponent();
        if (initialIp != null)
        {
            IpAddressTextBox.Text = initialIp;
        }
        PortTextBox.Text = initialPort.ToString();

        // Set dialog mode
        if (isEdit)
        {
            Title = "Edit Direct IP Connection";
            DialogTitle.Text = "Edit printer IP address and port";
            OkButton.Content = "Update Connection";
        }

        IpAddressTextBox.Focus();
    }

    private void OkClick(object sender, RoutedEventArgs e)
    {
        ErrorMessage.Text = "";

        string ip = IpAddressTextBox.Text.Trim();
        string portText = PortTextBox.Text.Trim();

        // Validate IP address
        if (string.IsNullOrEmpty(ip))
        {
            ErrorMessage.Text = "Please enter an IP address.";
            IpAddressTextBox.Focus();
            return;
        }

        if (!IPAddress.TryParse(ip, out _))
        {
            ErrorMessage.Text = "Invalid IP address format.";
            IpAddressTextBox.Focus();
            return;
        }

        // Validate port
        if (!int.TryParse(portText, NumberStyles.None, CultureInfo.InvariantCulture, out int port) || port < 1 || port > 65535)
        {
            ErrorMessage.Text = "Port must be between 1 and 65535.";
            PortTextBox.Focus();
            return;
        }

        IpAddress = ip;
        Port = port;
        DialogResult = true;
        Close();
    }

    private void CancelClick(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}

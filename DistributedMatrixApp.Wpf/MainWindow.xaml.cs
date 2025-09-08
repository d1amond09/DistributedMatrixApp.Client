using System.Collections.ObjectModel;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using DistributedMatrixApp.Common;
using DistributedMatrixApp.Common.Contracts;

namespace DistributedMatrixApp.Wpf;

public partial class MainWindow : Window
{
	private readonly ObservableCollection<ObservableCollection<double>> _matrixData;

	public MainWindow()
	{
		InitializeComponent();
		_matrixData = new ObservableCollection<ObservableCollection<double>>();
		MatrixDataGrid.ItemsSource = _matrixData;
		Log("Client started. Please generate a matrix.");
	}

	private void GenerateButton_Click(object sender, RoutedEventArgs e)
	{
		if (int.TryParse(MatrixSizeTextBox.Text, out int size) && size > 0)
		{
			GenerateMatrixGrid(size);
			Log($"Generated a new {size}x{size} matrix grid.");
		}
		else
		{
			MessageBox.Show("Please enter a valid positive integer for matrix size.");
		}
	}

	private void FillRandomButton_Click(object sender, RoutedEventArgs e)
	{
		if (_matrixData.Count == 0)
		{
			MessageBox.Show("Please generate the matrix first.");
			return;
		}

		var random = new Random();
		foreach (var row in _matrixData)
		{
			for (int i = 0; i < row.Count; i++)
			{
				row[i] = Math.Round(random.NextDouble() * 20 - 10, 2);
			}
		}
		Log("Matrix filled with random values.");
	}

	private void ResetButton_Click(object sender, RoutedEventArgs e)
	{
		if (_matrixData.Count == 0)
		{
			MessageBox.Show("Please generate the matrix first.");
			return;
		}

		foreach (var row in _matrixData)
		{
			for (int i = 0; i < row.Count; i++)
			{
				row[i] = 0;
			}
		}
		Log("Matrix has been reset to all zeros.");
	}

	private async void SendButton_Click(object sender, RoutedEventArgs e)
	{
		if (_matrixData.Count == 0)
		{
			Log("Error: Generate and fill a matrix before sending.");
			return;
		}

		double[][] matrixToSend = GetMatrixFromGrid();

		Log("Sending matrix to the server...");
		SendButton.IsEnabled = false;

		try
		{
			var response = await Task.Run(() => SendRequestToServer(matrixToSend));

			if (response != null)
			{
				Log($"Calculation successful! Time taken on server: {response.TimeMs} ms.");
				ShowResultWindow(response.ResultMatrix);
			}
			else
			{
				Log("Error: No valid response from the server.");
			}
		}
		catch (SocketException sockEx)
		{
			Log($"Network Error: Could not connect to the server. {sockEx.Message}");
		}
		catch (Exception ex)
		{
			Log($"An error occurred: {ex.Message}");
		}
		finally
		{
			SendButton.IsEnabled = true;
		}
	}

	private void GenerateMatrixGrid(int size)
	{
		_matrixData.Clear();
		MatrixDataGrid.Columns.Clear();

		for (int j = 0; j < size; j++)
		{
			var column = new DataGridTextColumn
			{
				Header = $"Col {j + 1}",
				Binding = new Binding($"[{j}]") { StringFormat = "F2" }
			};
			MatrixDataGrid.Columns.Add(column);
		}

		for (int i = 0; i < size; i++)
		{
			var row = new ObservableCollection<double>();
			for (int j = 0; j < size; j++)
			{
				row.Add(0.0);
			}
			_matrixData.Add(row);
		}
	}

	private double[][] GetMatrixFromGrid()
	{
		return _matrixData.Select(row => row.ToArray()).ToArray();
	}

	private async Task<CalculationResponse?> SendRequestToServer(double[][] matrixArray)
	{
		string serverIp = "127.0.0.1";
		int serverPort = 8000;

		using var client = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
		await client.ConnectAsync(serverIp, serverPort);

		var request = new CalculationRequest(matrixArray);
		await NetworkHelper.SendMessageAsync(client, request);

		var response = await NetworkHelper.ReceiveMessageAsync<CalculationResponse>(client);

		client.Shutdown(SocketShutdown.Both);
		return response;
	}

	private void Log(string message)
	{
		Dispatcher.Invoke(() =>
		{
			LogTextBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
			LogTextBox.ScrollToEnd();
		});
	}

	private void ShowResultWindow(double[][] resultMatrixArray)
	{
		var resultData = ArrayToObservableCollection(resultMatrixArray);
		var resultGrid = new DataGrid
		{
			ItemsSource = resultData,
			IsReadOnly = true,
			AutoGenerateColumns = false
		};

		for (int j = 0; j < resultMatrixArray[0].Length; j++)
		{
			var column = new DataGridTextColumn
			{
				Header = $"Col {j + 1}",
				Binding = new Binding($"[{j}]") { StringFormat = "F2" }
			};
			resultGrid.Columns.Add(column);
		}

		var resultWindow = new Window
		{
			Title = "Calculation Result",
			Width = 400,
			Height = 300,
			Content = resultGrid
		};
		resultWindow.Show();
	}

	private ObservableCollection<ObservableCollection<double>> ArrayToObservableCollection(double[][] array)
	{
		var collection = new ObservableCollection<ObservableCollection<double>>();
		foreach (var rowArray in array)
		{
			collection.Add(new ObservableCollection<double>(rowArray));
		}
		return collection;
	}

}
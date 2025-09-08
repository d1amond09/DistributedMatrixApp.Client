using System.Collections.ObjectModel;

namespace DistributedMatrixApp.Wpf.Models;

public class MatrixRow(int index, ObservableCollection<double> data)
{
	public int ItemIndex { get; set; } = index;
	public ObservableCollection<double> RowData { get; set; } = data;
}

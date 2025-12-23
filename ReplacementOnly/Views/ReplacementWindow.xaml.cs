using System;
using System.Windows;
using ReplacementOnly.ViewModels;

namespace ReplacementOnly.Views
{
    public partial class ReplacementWindow : System.Windows.Window
    {
        public ReplacementWindow()
        {
            InitializeComponent();
            var viewModel = (ReplacementWindowViewModel)DataContext;
            viewModel.SetTreeView(treeViewStructure);
        }
    }
}

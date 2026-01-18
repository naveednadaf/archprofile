using ArchPlugin.Model;
using Autodesk.AutoCAD.ApplicationServices;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using ArchPlugin;

namespace ArchPlugin
{
    /// <summary>
    /// Interaction logic for ArchInputWindow.xaml
    /// </summary>
    public partial class ArchInputWindow : Window
    {
        private Document _doc;

        public ArchInputWindow(Document doc)
        {
            InitializeComponent();
            _doc = doc;
        }

        private void DrawButton_Click(object sender, RoutedEventArgs e)
        {
            ArchParameters p = new ArchParameters
            {
                BaseLength = double.Parse(BaseLengthBox.Text),
                SideRise = double.Parse(SideRiseBox.Text),
                ArchRise = double.Parse(ArchRiseBox.Text),
                Thickness = double.Parse(ThicknessBox.Text)
            };

            ArchShape.DrawArchProfile(_doc, p);
            Close();
        }
    }
}

using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Wpf_HPGL_製図練習_5._20._2
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void Button_1(object sender, RoutedEventArgs e)
        {
            image.Source = null;
        }

        private void Button_2(object sender, RoutedEventArgs e)
        {
            
            OpenFileDialog openFileDialog = new OpenFileDialog();
            
            if (openFileDialog.ShowDialog() == true)
            {
                HPGLRenderer renderer =
                  new HPGLRenderer((int)DrawingBorder.ActualWidth, (int)DrawingBorder.ActualHeight);

                image.Source =
                    renderer.Render(
                    openFileDialog.FileName);
            }
     
            
        }

        private void Button_3(object sender, RoutedEventArgs e)
        {
            image.Source = null;
        }
    }
}
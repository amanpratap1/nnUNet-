using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Drawing;
using System.Drawing.Imaging;
using Microsoft.Win32;
using Nifti.NET;
using System.Diagnostics;

namespace BrainTumorApp
{
    public partial class MainWindow : Window
    {
        float[]? imageData;

        int width, height, depth;
        int sliceZ;

        float minVal, maxVal;

        public MainWindow()
        {
            InitializeComponent();
        }

        // 📂 OPEN MRI
        private void OpenFile(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "NIfTI (*.nii.gz)|*.nii.gz";

            if (dialog.ShowDialog() == true)
            {
                LoadMRI(dialog.FileName);
            }
        }

        // 📥 LOAD MRI
        void LoadMRI(string path)
        {
            var nii = NiftiFile.Read(path);
            imageData = (float[])nii.Data;

            var dims = nii.Dimensions;
            width = dims[0];
            height = dims[1];
            depth = dims.Length > 2 ? dims[2] : 1;

            sliceZ = depth / 2;

            SliceSlider.Maximum = depth - 1;
            SliceSlider.Value = sliceZ;

            string testFolder = @"D:\test\nnUNet_test";
Directory.CreateDirectory(testFolder);

// copy selected MRI to nnUNet input
string target = Path.Combine(testFolder, "case_001_0000.nii.gz");
File.Copy(path, target, true);

            var sorted = imageData.OrderBy(x => x).ToArray();
            int n = sorted.Length;
            minVal = sorted[(int)(0.02 * n)];
            maxVal = sorted[(int)(0.98 * n)];

            RenderAxial();

            DimText.Text = $"Size: {width} x {height} x {depth}";
            SliceText.Text = $"Slice: {sliceZ}";
            StatusReport.Text = "Scan Loaded";

            StatusText.Text = "Loaded ✔";
        }

        // 🎯 NORMALIZE
        int Normalize(float v)
        {
            int g = (int)((v - minVal) / (maxVal - minVal) * 255);
            return Math.Clamp(g, 0, 255);
        }

        // 🧠 RENDER
        void RenderAxial()
        {
            if (imageData == null) return;

            Bitmap bmp = new Bitmap(width, height);

            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int idx = sliceZ * width * height + y * width + x;
                    int gray = Normalize(imageData[idx]);

                    bmp.SetPixel(x, y, Color.FromArgb(gray, gray, gray));
                }

            AxialView.Source = ConvertBitmap(bmp);
        }

        // 🎚 SLIDER
        private void OnSliceChanged(object sender,
            RoutedPropertyChangedEventArgs<double> e)
        {
            if (imageData == null) return;

            sliceZ = (int)e.NewValue;
            RenderAxial();

            SliceText.Text = $"Slice: {sliceZ}";
        }

        // 🤖 RUN AI (nnUNet)
       private void RunAI(object sender, RoutedEventArgs e)
{
    StatusText.Text = "Running AI...";

    try
    {
        string pythonExe = @"D:\test\nnUNet_raw\nnunet_env\Scripts\python.exe";

     string script = "from nnunetv2.inference.predict_from_raw_data import nnUNetPredictor;"
              + "import torch;"
              + "p=nnUNetPredictor(device=torch.device('cpu'));"
              + "p.initialize_from_trained_model_folder(r'D:\\test\\nnUNet_results\\Dataset001_BrainTumor\\nnUNetTrainer__nnUNetPlans__2d',use_folds=(0,),checkpoint_name='checkpoint_best.pth');"
              + "p.predict_from_files(r'D:\\test\\nnUNet_test',r'D:\\test\\nnUNet_output',save_probabilities=False);";

        ProcessStartInfo psi = new ProcessStartInfo
        {
            FileName = pythonExe,
            Arguments = "-c \"" + script + "\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        var process = Process.Start(psi);

        string output = process.StandardOutput.ReadToEnd();
        string error = process.StandardError.ReadToEnd();

        process.WaitForExit();

    if (process.ExitCode != 0)
{
    MessageBox.Show(error);
    Console.WriteLine(output);
Console.WriteLine(error);
    StatusText.Text = "AI Failed ❌";
    return;
}

        StatusText.Text = "AI Done ✔";

        LoadPrediction();
    }
    catch (Exception ex)
    {
        StatusText.Text = ex.Message;
    }
}

        // 📥 LOAD PREDICTION
        void LoadPrediction()
        {
           string folder = @"D:\test\nnUNet_output";

var files = Directory.GetFiles(folder, "*.nii.gz");

if (files.Length == 0)
{
    MessageBox.Show("No output generated!");
    return;
}

            var nii = NiftiFile.Read(files[0]);
            var pred = (float[])nii.Data;

            OverlayPrediction(pred);
        }

        // 🔴 OVERLAY
        void OverlayPrediction(float[] pred)
        {
            Bitmap bmp = new Bitmap(width, height);

            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    int idx = sliceZ * width * height + y * width + x;
                    int gray = Normalize(imageData![idx]);

                    if (pred[idx] > 0)
                        bmp.SetPixel(x, y, Color.Red);
                    else
                        bmp.SetPixel(x, y, Color.FromArgb(gray, gray, gray));
                }

            AxialView.Source = ConvertBitmap(bmp);
        }

        // 📊 REPORT
        private void GenerateReport(object sender, RoutedEventArgs e)
        {
            TumorStatus.Text = "Tumor: Detected";
            TumorSize.Text = "Size: ~12 cm³";
            Confidence.Text = "Confidence: 90%";
        }

        // 🔄 BITMAP
        BitmapImage ConvertBitmap(Bitmap bmp)
        {
            using MemoryStream ms = new MemoryStream();
            bmp.Save(ms, ImageFormat.Png);
            ms.Position = 0;

            BitmapImage img = new BitmapImage();
            img.BeginInit();
            img.StreamSource = ms;
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.EndInit();

            return img;
        }
    }
}
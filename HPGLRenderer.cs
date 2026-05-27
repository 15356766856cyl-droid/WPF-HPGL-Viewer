using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.Windows;



namespace Wpf_HPGL_製図練習_5._20._2
{
    public class HPGLRenderer
    {
        //--------------------------------
        // 设置
        //--------------------------------

        public int canvasWidth ;
        public int canvasHeight ;

        public float scale;

        public float offsetX;
        public float offsetY;

        public int minX;
        public int minY;

        public int maxX;
        public int maxY;

        public int margin = 5;

        //--------------------------------
        // 状态
        //--------------------------------

        public PointF currentPoint;

        public bool penDown = false;

        public Color currentColor = Color.Black;

        //--------------------------------
        // Graphics
        //--------------------------------

        public Bitmap bitmap;

        public Graphics g;

        //--------------------------------
        // 构造
        //--------------------------------

        public HPGLRenderer(int canvasWidth, int canvasHeight)
        {   
            this.canvasWidth = canvasWidth;
            this.canvasHeight = canvasHeight;
            bitmap =
                new Bitmap(
                    canvasWidth,
                    canvasHeight);

            g =
                Graphics.FromImage(bitmap);

            g.Clear(Color.White);

            g.SmoothingMode =
                SmoothingMode.AntiAlias; //线条边缘平滑

            g.PixelOffsetMode =
                PixelOffsetMode.HighQuality; //修正半像素偏移

            g.CompositingQuality =
                CompositingQuality.HighQuality; //颜色混合质量

            g.InterpolationMode =
                InterpolationMode.HighQualityBicubic; //Bitmap缩放质量
        }

        //找出minx，y以及maxx，y
        private void CalculateBounds(string text)
        {
            string[] commands =
                text.Split(';');

            bool firstPoint = true;

            foreach (string raw in commands)
            {
                string cmd =
                    raw.Trim();

                if (!cmd.StartsWith("PA"))
                    continue;

                string data =
                    cmd.Substring(2);

                string[] xy =
                    data.Split(',');

                if (xy.Length < 2)
                    continue;

                int x =
                    int.Parse(xy[0]);

                int y =
                    int.Parse(xy[1]);

                if (firstPoint)
                {
                    minX = maxX = x;
                    minY = maxY = y;

                    firstPoint = false;
                }
                else
                {
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;

                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
        }

        // 坐标转换


        private PointF ConvertPoint(
            int hpglX,
            int hpglY)
        {
            float x =
                hpglX / scale- offsetX;

            float y =
                canvasHeight -
                hpglY / scale+
                offsetY;

            return new PointF(x, y);
        }


        // 主入口

        public BitmapSource Render(string path )
        {
            string text =
                File.ReadAllText(path);

            CalculateBounds(text);//计算max(x，y)

            double drawingWidth =
                 maxX - minX;

            int drawingHeight =
                 maxY - minY;

            double scaleX =
                (double)drawingWidth / canvasWidth;

            double scaleY =
                (double)drawingHeight / canvasHeight;


            scale =
                (float)Math.Max(scaleX, scaleY);

            //float remainX =           // 图形缩放后剩余多少空白
            //     canvasWidth -
            //     (float)(drawingWidth / scale);

            //float remainY =
            //    canvasHeight -
            //     (float)(drawingHeight / scale);

            //offsetX =
            //    minX / scale - remainX / 2;

            //offsetY =
            //    minY / scale - remainY / 2;

            offsetX =
                 minX / scale;

            offsetY =
                 minY / scale;

            currentPoint =
              ConvertPoint(0, 0);

            string[] commands =
                text.Split(';');

            foreach (string raw in commands)
            {
                string cmd =
                    raw.Trim();

                if (string.IsNullOrEmpty(cmd))
                    continue;

                //--------------------------------
                // PU
                //--------------------------------

                if (cmd.StartsWith("PU"))
                {
                    penDown = false;
                    continue;
                }

                //--------------------------------
                // PD
                //--------------------------------

                if (cmd.StartsWith("PD"))
                {
                    penDown = true;
                    continue;
                }

                //--------------------------------
                // SP
                //--------------------------------

                if (cmd.StartsWith("SP"))
                {
                    SetPenColor(cmd);
                    continue;
                }

                //--------------------------------
                // PA
                //--------------------------------

                if (cmd.StartsWith("PA"))
                {
                    DrawLine(cmd);
                    continue;
                }

                //--------------------------------
                // AA
                //--------------------------------

                if (cmd.StartsWith("AA"))
                {
                    DrawArc(cmd);
                    continue;
                }
            }

            return ConvertBitmapToImage();
        }

        //--------------------------------
        // 颜色
        //--------------------------------

        private void SetPenColor(string cmd)
        {
            string penNo =
                cmd.Substring(2);

            switch (penNo)
            {
                case "1":
                    currentColor = Color.Black;
                    break;

                case "2":
                    currentColor = Color.Red;
                    break;

                default:
                    currentColor = Color.Black;
                    break;
            }
        }

        //--------------------------------
        // 直线
        //--------------------------------

        private void DrawLine(string cmd)
        {
            string data =
                cmd.Substring(2);

            string[] xy =
                data.Split(',');

            if (xy.Length < 2)
                return;

            int hpglX =
                int.Parse(xy[0]);

            int hpglY =
                int.Parse(xy[1]);

            PointF newPoint =
                ConvertPoint(hpglX, hpglY);

            if (penDown)
            {
                using (Pen pen =
                    new Pen(currentColor, 2))
                {
                    g.DrawLine(
                        pen,
                        currentPoint,
                        newPoint);
                }
            }

            currentPoint = newPoint;  //更新当前坐标
        }

        //--------------------------------
        // 圆弧
        //--------------------------------

        private void DrawArc(string cmd)
        {
            string data =
                cmd.Substring(2);

            string[] values =
                data.Split(',');

            if (values.Length < 3)
                return;

            int centerHpglX =
                int.Parse(values[0]);

            int centerHpglY =
                int.Parse(values[1]);

            float sweepAngle =
                float.Parse(
                    values[2],
                    CultureInfo.InvariantCulture);//CultureInfo.InvariantCulture 它强制使用固定格式（小数点永远是 .，日期是 MM/dd/yyyy 等）

            PointF center =
                ConvertPoint(
                    centerHpglX,
                    centerHpglY);

            //--------------------------------
            // 半径
            //--------------------------------

            double dx =
                currentPoint.X - center.X;

            double dy =
                currentPoint.Y - center.Y;

            double radius =
                Math.Sqrt(
                    dx * dx + dy * dy);

            //--------------------------------
            // 起始角
            //--------------------------------

            double startAngle =
                Math.Atan2(
                    -(currentPoint.Y - center.Y),
                    currentPoint.X - center.X);//返回弧度

            double startDegree =
                startAngle * 180 / Math.PI;

            //--------------------------------
            // 外接矩形
            //--------------------------------

            RectangleF rect =
                    new RectangleF(
                    (float)(center.X - radius),
                    (float)(center.Y - radius),
                    (float)radius * 2,
                    (float)radius * 2);

            //--------------------------------
            // 画圆弧
            //--------------------------------

            using (Pen pen =
                new Pen(currentColor, 2))
            {
                g.DrawArc(
                    pen,
                    rect,
                    (float)-startDegree,
                    -sweepAngle);
            }

            //--------------------------------
            // 更新 currentPoint
            //--------------------------------

            double endAngle =
                startAngle  +
                sweepAngle * Math.PI / 180.0;

            float endX =
                (float)(
                    center.X +
                    radius *
                    Math.Cos(endAngle));

            float endY =
                (float)(
                    center.Y -
                    radius *
                    Math.Sin(endAngle));

            currentPoint =
                new PointF(endX, endY);
        }



        //--------------------------------
        // Bitmap -> BitmapSource
        //--------------------------------
        private BitmapSource ConvertBitmapToImage()
        {
            using (MemoryStream stream =
                new MemoryStream())
            {
                bitmap.Save(
                    stream,
                    ImageFormat.Png);

                stream.Seek(
                    0,
                    SeekOrigin.Begin);

                return BitmapFrame.Create(
                    stream,
                    BitmapCreateOptions.None,
                    BitmapCacheOption.OnLoad);
            }
        }
    }
}
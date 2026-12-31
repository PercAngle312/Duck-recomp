// Build together with ControllerGuide.cs into a console test program.
using System;
using System.Drawing;
using System.IO;
using Guide = ControllerGuide;

internal static class TestControllerGuide
{
    private static void Check(bool condition)
    {
        if (!condition) throw new Exception("Controller guide assertion failed.");
    }

    public static void Main(string[] args)
    {
        Check(Guide.LayoutFor("Xbox") == Guide.LayoutKind.Xbox);
        Check(Guide.LayoutFor("PS5") == Guide.LayoutKind.PS5);
        Check(Guide.LayoutFor("N64") == Guide.LayoutKind.Keyboard);
        Check(Guide.Labels[(int)Guide.LayoutKind.Xbox][1] == "B / X");
        Check(Guide.Labels[(int)Guide.LayoutKind.PS5][4] == "L1");
        Check(Guide.Labels[(int)Guide.LayoutKind.Keyboard][6] == "U I P O");
        Check(Guide.Fit(0, 0, 0, 0).IsEmpty);

        foreach (var client in new [] {
            new Rectangle(10, 20, 640, 480),
            new Rectangle(-1280, 0, 1280, 720),
            new Rectangle(0, 0, 3840, 2160)
        })
        {
            Rectangle box = Guide.Fit(client.Left, client.Top, client.Width, client.Height);
            Check(client.Contains(box));
            Check(Math.Abs((box.Left - client.Left) - (client.Right - box.Right)) <= 1);
            foreach (Guide.LayoutKind layout in Enum.GetValues(typeof(Guide.LayoutKind)))
            {
                Check(Guide.Labels[(int)layout].Length == Guide.Original.Length);
                using (Bitmap image = new Bitmap(box.Width, box.Height))
                {
                    using (Graphics g = Graphics.FromImage(image)) Guide.PaintGuide(g, box.Size, layout);
                    int light = 0;
                    for (int x = 0; x < image.Width; x++)
                        for (int y = 0; y < image.Height; y++)
                            if (image.GetPixel(x, y).GetBrightness() > 0.6f) light++;
                    Check(light > image.Width / 2);
                    if (args.Length == 1)
                        image.Save(Path.Combine(args[0], layout.ToString() + client.Width + ".png"));
                }
            }
        }
        Console.WriteLine("Controller guide mappings, placement and nine offscreen renders passed.");
    }
}

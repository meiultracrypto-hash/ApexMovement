// ApexMovement, 2026-12-26: support single-file startup, embedded assets and user data paths.
// Modified for ApexMovement by meiultracrypto-hash (NohBoard v1.3.0).
// Clean the edges of mouse artwork when drawing on a transparent canvas.
// Local snapshot last modified 2026-12-19. Imported and documented 2026-12-22.
// Earlier individual edit dates are unavailable. See THIRD_PARTY_NOTICES.md.
/*
Copyright (C) 2016 by Eric Bataille <e.c.p.bataille@gmail.com>

This program is free software: you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation, either version 2 of the License, or
(at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with this program.  If not, see <http://www.gnu.org/licenses/>.
*/

namespace ThoNohT.NohBoard.Extra
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;

    /// <summary>
    /// A cache for images.
    /// </summary>
    public static class ImageCache
    {
        /// <summary>
        /// A dictionary containing the cached images.
        /// </summary>
        private static Dictionary<string, Image> Buffer { get; } = new Dictionary<string, Image>();

        /// <summary>
        /// Loads the image for the specified filename, in the currently loaded style. If the image exists in cache,
        /// it is returned from there, otherwise the file is opened and stored in the cache.
        /// </summary>
        /// <param name="filename">The filename of the image to load.</param>
        /// <returns>The loaded image.</returns>
        public static Image Get(string filename)
        {
            var specificPath = FileHelper.GetStyleImagePath(filename);
            if (!Buffer.ContainsKey(specificPath))
            {
                using (var stream = BundledFiles.Open(specificPath))
                using (var image = Image.FromStream(stream))
                    Buffer.Add(specificPath, new Bitmap(image));
            }

            var original = Buffer[specificPath];
            if (!TransparentCanvas || GlobalSettings.Settings.LoadedGlobalStyle ||
                !string.Equals(GlobalSettings.Settings.LoadedCategory, "joao7yt", StringComparison.OrdinalIgnoreCase) ||
                original.Height != 219 ||
                !(original.Width == 63 && filename.StartsWith("left", StringComparison.OrdinalIgnoreCase) ||
                  original.Width == 62 && filename.StartsWith("right", StringComparison.OrdinalIgnoreCase)))
                return original;

            // Keep the unmodified brush available for opaque mode and the editor.
            var key = specificPath + "|transparent";
            if (!Buffer.ContainsKey(key))
                Buffer.Add(key, RemoveMouseMatte(original));
            return Buffer[key];
        }

        internal static bool TransparentCanvas { get; set; }

        // The bundled mouse halves have lime mixed into the antialiased outline.
        // Remove the matte before texture scaling. A color-key window only supports
        // binary coverage, so retain pixels with at least half foreground coverage.
        private static Bitmap RemoveMouseMatte(Image original)
        {
            var bitmap = new Bitmap(original);
            for (var y = 0; y < bitmap.Height; y++)
            for (var x = 0; x < bitmap.Width; x++)
            {
                var c = bitmap.GetPixel(x, y);
                var green = c.G - Math.Max(c.R, c.B);
                if (green <= 0 || c.A == 0) continue;

                var coverage = 255 - green;
                if (c.A * coverage < 128 * 255)
                {
                    bitmap.SetPixel(x, y, Color.Transparent);
                    continue;
                }

                var red = c.R * 255 / coverage;
                var blue = c.B * 255 / coverage;
                bitmap.SetPixel(x, y, Color.FromArgb(red, (red + blue) / 2, blue));
            }
            return bitmap;
        }
    }
}

using NUnit.Framework;
using UnityEngine;
using Chu2uDungeon.Core;

namespace Chu2uDungeon.Tests.EditMode
{
    public class PaletteAndPixelSnapTests
    {
        [Test]
        public void SwatchUV_TargetsExactCellCenter()
        {
            Vector2 topLeft = Chu2uPalette.SwatchUV(0, 0);
            Assert.AreEqual(0.5f / 16f, topLeft.x, 1e-5f);
            Assert.AreEqual(1f - (0.5f / 16f), topLeft.y, 1e-5f);

            Vector2 row4Col9 = Chu2uPalette.SwatchUV(4, 9);
            Assert.AreEqual(9.5f / 16f, row4Col9.x, 1e-5f);
            Assert.AreEqual(1f - (4.5f / 16f), row4Col9.y, 1e-5f);
        }

        [Test]
        public void OfficialChu2uHex_ParsesAccurately()
        {
            Color expected = new Color(0xD4 / 255f, 0xDA / 255f, 0x7B / 255f, 1f);
            Assert.AreEqual(expected.r, Chu2uPalette.Chu2uLime.r, 0.005f);
            Assert.AreEqual(expected.g, Chu2uPalette.Chu2uLime.g, 0.005f);
            Assert.AreEqual(expected.b, Chu2uPalette.Chu2uLime.b, 0.005f);
        }
    }
}

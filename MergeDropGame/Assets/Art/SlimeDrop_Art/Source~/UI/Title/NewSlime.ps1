param([string]$FontPath, [string]$OutPath)
Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'

$W = 1536; $H = 512
$text = [string]::Concat([char]0xC0C8, ' ', [char]0xC2AC, [char]0xB77C, [char]0xC784, '!')   # "새 슬라임!"

$pfc = New-Object System.Drawing.Text.PrivateFontCollection
$pfc.AddFontFile($FontPath)
$family = $pfc.Families[0]

$bmp = New-Object System.Drawing.Bitmap($W, $H, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'AntiAlias'
$g.PixelOffsetMode = 'HighQuality'
$g.Clear([System.Drawing.Color]::Transparent)

# Text outline path, fitted into the canvas with margin for the stroke
$path = New-Object System.Drawing.Drawing2D.GraphicsPath
$fmt = [System.Drawing.StringFormat]::GenericTypographic
$path.AddString($text, $family, 0, 300, (New-Object System.Drawing.PointF(0, 0)), $fmt)
$b = $path.GetBounds()
$margin = 60
$scale = [Math]::Min(($W - 2 * $margin) / $b.Width, ($H - 2 * $margin) / $b.Height)
$m = New-Object System.Drawing.Drawing2D.Matrix
$m.Translate($W / 2, $H / 2)
$m.Scale($scale, $scale)
$m.Translate(-($b.X + $b.Width / 2), -($b.Y + $b.Height / 2))
$path.Transform($m)
$b = $path.GetBounds()

# Thick black outline (drawn under the fill so it only grows outward)
$outline = New-Object System.Drawing.Pen([System.Drawing.Color]::Black, 44)
$outline.LineJoin = 'Round'
$g.DrawPath($outline, $path)

# Flat yellow fill (#F6EF0F)
$fill = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 0xF6, 0xEF, 0x0F))
$g.FillPath($fill, $path)

# Inner black line so the fill edge stays crisp
$inner = New-Object System.Drawing.Pen([System.Drawing.Color]::Black, 8)
$inner.LineJoin = 'Round'
$g.DrawPath($inner, $path)

# White highlight: short curve and a dot on the first glyph's upper-left, clipped to the letters
$g.SetClip($path)
$white = New-Object System.Drawing.Pen([System.Drawing.Color]::White, 16)
$white.StartCap = 'Round'; $white.EndCap = 'Round'
# Ring of the last syllable's 'ㅇ' (thickest stroke): follow its upper-left curve
$cx = 1188; $cy = 186; $r = 60
$g.DrawArc($white, [single]($cx - $r), [single]($cy - $r * 0.92), [single](2 * $r), [single](2 * $r * 0.92), 190, 55)
$dot = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
$a = 268 * [Math]::PI / 180
$g.FillEllipse($dot, [single]($cx + $r * [Math]::Cos($a) - 10), [single]($cy + $r * 0.92 * [Math]::Sin($a) - 10), 20, 20)
$g.ResetClip()

$g.Dispose()
$bmp.Save($OutPath, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
"saved $OutPath bounds=$b"

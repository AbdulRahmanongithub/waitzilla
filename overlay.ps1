# Dancing desktop overlay. Stays open while any fresh marker file exists in the state folder.
# -Snapshot <png> renders a contact sheet of poses to a file and exits (no window shown).
# -Export <folder> writes the two characters as transparent PNGs (used by Waitzilla.exe).
param([string]$Snapshot, [string]$Export)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase

$root = $PSScriptRoot
$stateDir = Join-Path $env:TEMP 'claude-dance-overlay'
$cfg = Get-Content (Join-Path $root 'config.json') -Raw | ConvertFrom-Json

$mutex = $null
if (-not $Snapshot -and -not $Export) {
    $created = $false
    $mutex = New-Object System.Threading.Mutex($true, 'Local\ClaudeDanceOverlay', [ref]$created)
    if (-not $created) { exit 0 }
}

# A limb is a rounded line hanging down from its joint, so rotating the canvas rotates the joint.
function New-Limb($name, $x, $y, $len, $width, $color, $inner) {
@"
<Canvas Canvas.Left="$x" Canvas.Top="$y">
  <Canvas.RenderTransform><RotateTransform x:Name="$name"/></Canvas.RenderTransform>
  <Line X2="0" Y2="$len" Stroke="$color" StrokeThickness="$width" StrokeStartLineCap="Round" StrokeEndLineCap="Round"/>
  $inner
</Canvas>
"@
}
function New-Arm($p, $side, $x, $y, $upper, $lower, $w, $color, $hand) {
    $h = "<Ellipse Canvas.Left=`"-8`" Canvas.Top=`"$($lower - 6)`" Width=`"16`" Height=`"16`" Fill=`"$hand`"/>"
    New-Limb "${p}Arm$side" $x $y $upper $w $color (New-Limb "${p}Fore$side" 0 $upper $lower $w $color $h)
}
function New-Leg($p, $side, $x, $len, $w, $color, $shoe) {
    $f = "<Path Data=`"M-7,$($len - 3) L7,$($len - 3) Q17,$($len + 1) 17,$($len + 8) L-8,$($len + 8) Z`" Fill=`"$shoe`"/>"
    New-Limb "${p}Leg$side" $x 0 $len $w $color (New-Limb "${p}Shin$side" 0 $len $len $w $color $f)
}

# Davara: a filter-coffee tumbler robot with a moustache and a gold-bordered veshti.
$davara = @"
$(New-Arm 'd' 'L' -30 -72 32 30 11 '#B87333' '#E8C39E')
$(New-Leg 'd' 'L' -13 38 12 '#8A5A2B' '#3B2A20')
$(New-Leg 'd' 'R' 13 38 12 '#8A5A2B' '#3B2A20')
<Path Data="M-33,-82 Q0,-94 33,-82 L27,-8 Q0,2 -27,-8 Z" Fill="{StaticResource Brass}"/>
<Path Data="M-31,-62 Q0,-54 31,-62 M-29,-46 Q0,-38 29,-46" Stroke="#8A5A2B" StrokeThickness="2.5"/>
<Path Data="M-28,-20 Q0,-12 28,-20 L34,30 Q0,40 -34,30 Z" Fill="#FFF8E7"/>
<Path Data="M-33.5,24 Q0,34 33.5,24 L34,30 Q0,40 -34,30 Z" Fill="#D9A21B"/>
<Path Data="M4,-15 L12,-15 L16,33 L6,35 Z" Fill="#D9A21B" Opacity="0.75"/>
<Canvas Canvas.Top="-86">
  <Canvas.RenderTransform><RotateTransform x:Name="dHead"/></Canvas.RenderTransform>
  <Path Data="M-24,2 L-31,-56 L31,-56 L24,2 Q0,9 -24,2 Z" Fill="{StaticResource Steel}"/>
  <Path Data="M-35,-56 Q0,-66 35,-56 Q0,-46 -35,-56 Z" Fill="#DDE4EA"/>
  <Path Data="M-29,-57 Q-26,-72 -13,-68 Q-4,-80 8,-69 Q24,-74 29,-57 Q0,-49 -29,-57 Z" Fill="#F3DDBB"/>
  <Path Data="M-8,-74 Q-14,-83 -7,-90 Q-1,-97 -7,-104 M9,-75 Q3,-84 10,-92 Q15,-98 10,-105" Stroke="#CCFFFFFF" StrokeThickness="3" StrokeStartLineCap="Round" StrokeEndLineCap="Round"/>
  <Ellipse Canvas.Left="-18" Canvas.Top="-42" Width="13" Height="15" Fill="#26201C"/>
  <Ellipse Canvas.Left="5" Canvas.Top="-42" Width="13" Height="15" Fill="#26201C"/>
  <Ellipse Canvas.Left="-14" Canvas.Top="-40" Width="5" Height="5" Fill="White"/>
  <Ellipse Canvas.Left="9" Canvas.Top="-40" Width="5" Height="5" Fill="White"/>
  <Path Data="M0,-21 Q-9,-28 -17,-20 Q-23,-15 -27,-22 Q-25,-8 -14,-10 Q-5,-11 0,-17 Q5,-11 14,-10 Q25,-8 27,-22 Q23,-15 17,-20 Q9,-28 0,-21 Z" Fill="#3B2A20"/>
  <Path Data="M-7,-6 Q0,0 7,-6" Stroke="#3B2A20" StrokeThickness="2.5" StrokeStartLineCap="Round" StrokeEndLineCap="Round"/>
</Canvas>
$(New-Arm 'd' 'R' 30 -72 32 30 11 '#CD8540' '#E8C39E')
"@

# Minmini: a firefly dancer with a glowing lantern skirt.
$minmini = @"
<Canvas Canvas.Top="-62">
  <Canvas.RenderTransform><ScaleTransform x:Name="mWings"/></Canvas.RenderTransform>
  <Path Data="M0,0 Q-62,-56 -70,-8 Q-62,24 0,6 Z M0,0 Q62,-56 70,-8 Q62,24 0,6 Z" Fill="#8CC9F5EE" Stroke="#CCFFFFFF" StrokeThickness="1.5"/>
</Canvas>
$(New-Arm 'm' 'L' -17 -68 28 27 8 '#3E9C93' '#5CC4B8')
$(New-Leg 'm' 'L' -9 38 8 '#3E9C93' '#F2B705')
$(New-Leg 'm' 'R' 9 38 8 '#5CC4B8' '#F2B705')
<Path Data="M-19,-74 Q0,-82 19,-74 L12,-26 L-12,-26 Z" Fill="#3D348B"/>
<Path Data="M-18,-66 Q0,-56 18,-66" Stroke="#F2B705" StrokeThickness="3"/>
<Canvas Canvas.Top="-30">
  <Canvas.RenderTransform><TransformGroup><ScaleTransform x:Name="mSkirtS"/><RotateTransform x:Name="mSkirt"/></TransformGroup></Canvas.RenderTransform>
  <Ellipse x:Name="mGlow" Canvas.Left="-75" Canvas.Top="-38" Width="150" Height="130" Fill="{StaticResource Glow}"/>
  <Path Data="M-13,0 L13,0 Q42,22 45,48 Q36,58 27,49 Q18,60 9,51 Q0,61 -9,51 Q-18,60 -27,49 Q-36,58 -45,48 Q-42,22 -13,0 Z" Fill="{StaticResource Lantern}"/>
  <Path Data="M-5,2 Q-20,28 -26,48 M5,2 Q20,28 26,48 M0,2 L0,52" Stroke="#C98A00" StrokeThickness="2"/>
  <Rectangle Canvas.Left="-14" Canvas.Top="-3" Width="28" Height="7" RadiusX="3" RadiusY="3" Fill="#5B4FC7"/>
</Canvas>
<Canvas Canvas.Top="-76">
  <Canvas.RenderTransform><RotateTransform x:Name="mHead"/></Canvas.RenderTransform>
  <Path Data="M-10,-48 Q-16,-68 -27,-70 M10,-48 Q16,-68 27,-70" Stroke="#29235C" StrokeThickness="3" StrokeStartLineCap="Round"/>
  <Ellipse Canvas.Left="-33" Canvas.Top="-76" Width="11" Height="11" Fill="#FFE45C"/>
  <Ellipse Canvas.Left="22" Canvas.Top="-76" Width="11" Height="11" Fill="#FFE45C"/>
  <Ellipse Canvas.Left="-28" Canvas.Top="-53" Width="56" Height="50" Fill="#29235C"/>
  <Ellipse Canvas.Left="-23" Canvas.Top="-43" Width="46" Height="44" Fill="#5CC4B8"/>
  <Path Data="M-24,-24 Q-20,-50 3,-46 Q24,-46 24,-24 Q14,-36 2,-37 Q-14,-36 -24,-24 Z" Fill="#29235C"/>
  <Path Data="M-15,-20 Q-9,-28 -3,-20 M3,-20 Q9,-28 15,-20" Stroke="#1B1740" StrokeThickness="3" StrokeStartLineCap="Round" StrokeEndLineCap="Round"/>
  <Path Data="M-7,-11 Q0,-2 7,-11 Z" Fill="#1B1740"/>
  <Ellipse Canvas.Left="-19" Canvas.Top="-15" Width="8" Height="5" Fill="#80FFB347"/>
  <Ellipse Canvas.Left="11" Canvas.Top="-15" Width="8" Height="5" Fill="#80FFB347"/>
</Canvas>
$(New-Arm 'm' 'R' 17 -68 28 27 8 '#5CC4B8' '#5CC4B8')
"@

$sparks = (0..9 | ForEach-Object { "<Ellipse x:Name=`"s$_`" Width=`"7`" Height=`"7`" Fill=`"#FFE45C`"/>" }) -join "`n"

$xaml = @"
<Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
  Title="Claude dance overlay" Width="440" Height="310" WindowStyle="None" AllowsTransparency="True" Background="Transparent"
  Topmost="True" ShowInTaskbar="False" ShowActivated="False" ResizeMode="NoResize" Focusable="False" IsHitTestVisible="False">
<Window.Resources>
  <LinearGradientBrush x:Key="Brass" EndPoint="1,0"><GradientStop Color="#B87333"/><GradientStop Color="#F0B56B" Offset="0.4"/><GradientStop Color="#A8642A" Offset="1"/></LinearGradientBrush>
  <LinearGradientBrush x:Key="Steel" EndPoint="1,0"><GradientStop Color="#9AA7B2"/><GradientStop Color="#F1F5F8" Offset="0.4"/><GradientStop Color="#94A1AD" Offset="1"/></LinearGradientBrush>
  <LinearGradientBrush x:Key="Lantern" EndPoint="0,1"><GradientStop Color="#F2B705"/><GradientStop Color="#FFF3A3" Offset="1"/></LinearGradientBrush>
  <RadialGradientBrush x:Key="Glow"><GradientStop Color="#99FFE45C"/><GradientStop Color="#00FFE45C" Offset="1"/></RadialGradientBrush>
</Window.Resources>
<Canvas x:Name="Stage" Width="440" Height="310">
  <Ellipse Canvas.Left="65" Canvas.Top="284" Width="110" Height="16" Fill="#55000000"/>
  <Ellipse Canvas.Left="265" Canvas.Top="284" Width="110" Height="16" Fill="#55000000"/>
  $sparks
  <Canvas><Canvas.RenderTransform><TransformGroup><ScaleTransform x:Name="dFlip"/><TranslateTransform x:Name="dPos"/></TransformGroup></Canvas.RenderTransform>$davara</Canvas>
  <Canvas><Canvas.RenderTransform><TransformGroup><ScaleTransform x:Name="mFlip"/><TranslateTransform x:Name="mPos"/></TransformGroup></Canvas.RenderTransform>$minmini</Canvas>
</Canvas>
</Window>
"@

$win = [Windows.Markup.XamlReader]::Parse($xaml)
$n = @{}
[regex]::Matches($xaml, 'x:Name="(\w+)"') | ForEach-Object { $k = $_.Groups[1].Value; $n[$k] = $win.FindName($k) }

$FLOOR = 282.0
$TAU = 2 * [Math]::PI
$script:arms = @{}

# Two-bone IK keeps the shoes planted while the hips move.
function Set-Leg($p, $side, $hipX, $hipY, $footX, $footY, [double]$len, [double]$bend) {
    $dx = $footX - $hipX; $dy = $footY - $hipY
    $dist = [Math]::Min([Math]::Sqrt($dx * $dx + $dy * $dy), 2 * $len - 0.1)
    $base = [Math]::Atan2(-$dx, $dy) * 180 / [Math]::PI
    $k = [Math]::Acos($dist / (2 * $len)) * 180 / [Math]::PI
    $n["${p}Leg$side"].Angle = $base + $bend * $k
    $n["${p}Shin$side"].Angle = -2 * $bend * $k
}

function Set-Dancer($p, $beat, $centerX, $hipW, $hipH, $snap) {
    $s = [Math]::Sin($beat * $TAU / 2)          # sway, one cycle per two beats
    $b = [Math]::Abs([Math]::Sin($beat * $TAU / 2))
    $q = [Math]::Sin($beat * $TAU)
    $move = [int][Math]::Floor($beat / 8) % 4
    $hx = 9 * $s; $hy = 7 * $b
    $liftL = 0; $liftR = 0; $flip = 1.0
    # Angles: 0 hangs down; left arm raises with +, right arm with -.
    switch ($move) {
        0 { $a = (150 + 15 * $s), (20 + 25 * $q), (-150 + 15 * $s), (-20 + 25 * $q)            # both arms up, sway
            $liftL = 9 * [Math]::Max(0.0, $s); $liftR = 9 * [Math]::Max(0.0, -$s) }
        1 { $a = (75 + 60 * $s), (60 - 30 * $s), (-75 + 60 * $s), (-60 - 30 * $s)              # alternate pumps
            $hx = 14 * $s }
        2 { $a = (50 + 10 * $q), (-105 + 20 * $q), (-125 + 25 * $q), (-35 - 25 * $q)           # hand on hip, other waves
            $liftR = 16 * [Math]::Max(0.0, $s) }
        3 { $a = (95 + 12 * $q), (15 * $q), (-95 + 12 * $q), (15 * $q)                         # arms wide, spin
            $local = $beat % 8
            if ($local -ge 2 -and $local -lt 6) { $flip = [Math]::Cos(($local - 2) / 4 * $TAU * 2) } }
    }
    $names = "${p}ArmL", "${p}ForeL", "${p}ArmR", "${p}ForeR"
    for ($i = 0; $i -lt 4; $i++) {
        $k = $names[$i]
        if ($snap -or -not $script:arms.ContainsKey($k)) { $script:arms[$k] = $a[$i] }
        else { $script:arms[$k] += ($a[$i] - $script:arms[$k]) * 0.28 }
        $n[$k].Angle = $script:arms[$k]
    }
    if ([Math]::Abs($flip) -lt 0.12) { $flip = if ($flip -lt 0) { -0.12 } else { 0.12 } }
    $n["${p}Flip"].ScaleX = $flip
    $n["${p}Head"].Angle = 7 * $s + 3 * $q
    $n["${p}Pos"].X = $centerX + $hx
    $n["${p}Pos"].Y = $FLOOR - $hipH + $hy
    $foot = $hipH - $hy - 8
    Set-Leg $p 'L' (-$hipW) 0 (-$hipW - 7 - $hx) ($foot - $liftL) 38 1
    Set-Leg $p 'R' $hipW 0 ($hipW + 7 - $hx) ($foot - $liftR) 38 (-1)
}

function Set-Frame($t, $snap) {
    $beat = $t * [double]$cfg.bpm / 60
    Set-Dancer 'd' $beat 120 13 80 $snap
    Set-Dancer 'm' ($beat + 1) 320 9 80 $snap     # one beat apart, so they sway opposite ways
    $q = [Math]::Sin($beat * $TAU)
    $n.mSkirt.Angle = -9 * [Math]::Sin(($beat + 0.7) * $TAU / 2)
    $n.mSkirtS.ScaleX = 1 + 0.08 * $q
    $n.mWings.ScaleX = 0.85 + 0.15 * [Math]::Sin($t * 22)
    $n.mGlow.Opacity = 0.65 + 0.35 * $q
    for ($i = 0; $i -lt 10; $i++) {
        $life = ($t * (0.12 + 0.013 * $i) + $i * 0.37) % 1
        $e = $n["s$i"]
        [Windows.Controls.Canvas]::SetLeft($e, 25 + ($i * 97 % 390) + 14 * [Math]::Sin($t * 1.7 + $i))
        [Windows.Controls.Canvas]::SetTop($e, 270 - 230 * $life)
        $e.Opacity = [Math]::Sin($life * [Math]::PI) * 0.8
    }
}

if ($Export) {
    $stage = $n.Stage; $win.Content = $null
    Set-Frame 0.25 $true
    $n.mGlow.Visibility = 'Hidden'
    foreach ($i in 0, 1) {
        for ($k = 0; $k -lt $stage.Children.Count; $k++) { $stage.Children[$k].Visibility = if ($k -eq 12 + $i) { 'Visible' } else { 'Hidden' } }
        $stage.Measure((New-Object Windows.Size(440, 310))); $stage.Arrange((New-Object Windows.Rect(0, 0, 440, 310))); $stage.UpdateLayout()
        $bmp = New-Object Windows.Media.Imaging.RenderTargetBitmap(880, 620, 192, 192, ([Windows.Media.PixelFormats]::Pbgra32)); $bmp.Render($stage)
        $dir = Join-Path $Export ($i + 1); [void][IO.Directory]::CreateDirectory($dir)
        $enc = New-Object Windows.Media.Imaging.PngBitmapEncoder; $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
        $fs = [IO.File]::Create((Join-Path $dir 'f001.png')); $enc.Save($fs); $fs.Close()
    }
    exit 0
}

if ($Snapshot) {
    $stage = $n.Stage
    $win.Content = $null
    $visual = New-Object Windows.Media.DrawingVisual
    $dc = $visual.RenderOpen()
    $beats = 0.5, 1.5, 8.5, 9.5, 16.5, 17.5, 24.5, 26.7
    for ($i = 0; $i -lt $beats.Count; $i++) {
        Set-Frame ($beats[$i] * 60 / [double]$cfg.bpm) $true
        $stage.Measure((New-Object Windows.Size(440, 310))); $stage.Arrange((New-Object Windows.Rect(0, 0, 440, 310))); $stage.UpdateLayout()
        $bmp = New-Object Windows.Media.Imaging.RenderTargetBitmap(440, 310, 96, 96, ([Windows.Media.PixelFormats]::Pbgra32))
        $bmp.Render($stage)
        $r = New-Object Windows.Rect(($i % 4 * 440), ([Math]::Floor($i / 4) * 310), 440, 310)
        $bg = if ($i % 2) { '#E9EDF2' } else { '#2B3440' }
        $dc.DrawRectangle((New-Object Windows.Media.SolidColorBrush([Windows.Media.ColorConverter]::ConvertFromString($bg))), $null, $r)
        $dc.DrawImage($bmp, $r)
    }
    $dc.Close()
    $sheet = New-Object Windows.Media.Imaging.RenderTargetBitmap(1760, 620, 96, 96, ([Windows.Media.PixelFormats]::Pbgra32))
    $sheet.Render($visual)
    $enc = New-Object Windows.Media.Imaging.PngBitmapEncoder
    $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($sheet))
    $fs = [IO.File]::Create($Snapshot); $enc.Save($fs); $fs.Close()
    exit 0
}

# Click-through, and hidden from Alt+Tab.
Add-Type -Namespace Dance -Name Native -MemberDefinition @'
[DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
[DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
'@
$win.Add_SourceInitialized({
    $h = (New-Object Windows.Interop.WindowInteropHelper($win)).Handle
    $style = [Dance.Native]::GetWindowLong($h, -20)
    [void][Dance.Native]::SetWindowLong($h, -20, ($style -bor 0x20 -bor 0x80 -bor 0x08000000))
})
$area = [Windows.SystemParameters]::WorkArea
$win.Left = if ($cfg.side -eq 'left') { $area.Left + 10 } else { $area.Right - $win.Width - 10 }
$win.Top = $area.Bottom - $win.Height
$win.Opacity = 0

function Test-Working {
    $cutoff = (Get-Date).AddMinutes(-[double]$cfg.maxMinutes)
    foreach ($f in Get-ChildItem $stateDir -Filter *.on -ErrorAction SilentlyContinue) { if ($f.LastWriteTime -gt $cutoff) { return $true } }
    return $false
}

$player = $null
$track = Get-ChildItem (Join-Path $root 'music') -File -ErrorAction SilentlyContinue |
    Where-Object { $_.Extension -in '.mp3', '.m4a', '.wav', '.wma' } | Sort-Object @{ Expression = { $_.Name -ne $cfg.song } }, Name | Select-Object -First 1
if ($track) {
    $player = New-Object Windows.Media.MediaPlayer
    $player.Add_MediaEnded({ $player.Position = [TimeSpan]::Zero; $player.Play() })
    $player.Volume = 0
    $player.Open([Uri]$track.FullName)
    $player.Play()
}

$clock = [Diagnostics.Stopwatch]::StartNew()
$script:working = $true
$script:nextCheck = 0.0
$timer = New-Object Windows.Threading.DispatcherTimer([Windows.Threading.DispatcherPriority]::Render)
$timer.Interval = [TimeSpan]::FromMilliseconds(30)
$timer.Add_Tick({
    $t = $clock.Elapsed.TotalSeconds
    if ($t -ge $script:nextCheck) { $script:working = Test-Working; $script:nextCheck = $t + 0.3 }
    $step = if ($script:working) { 0.08 } else { -0.08 }
    $win.Opacity = [Math]::Max(0.0, [Math]::Min(1.0, $win.Opacity + $step))
    if ($player) { $player.Volume = $win.Opacity * [double]$cfg.volume }
    if (-not $script:working -and $win.Opacity -le 0) { $timer.Stop(); $win.Close(); return }
    Set-Frame $t $false
})
$timer.Start()
[void]$win.ShowDialog()
if ($player) { $player.Close() }
$mutex.ReleaseMutex()

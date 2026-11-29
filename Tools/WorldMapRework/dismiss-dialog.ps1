# 关闭 Unity「生成完成」模态框：找到对话框窗口置前并发送 Enter。
Add-Type -AssemblyName System.Windows.Forms
$sig = @'
[DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string n);
[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
[DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc cb, IntPtr l);
public delegate bool EnumWindowsProc(IntPtr h, IntPtr l);
[DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, System.Text.StringBuilder t, int n);
[DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
'@
Add-Type -MemberDefinition $sig -Name U -Namespace W
$targets = New-Object System.Collections.ArrayList
$cb = [W.U+EnumWindowsProc]{
    param($h, $l)
    if ([W.U]::IsWindowVisible($h)) {
        $sb = New-Object System.Text.StringBuilder 256
        [W.U]::GetWindowText($h, $sb, 256) | Out-Null
        $t = $sb.ToString()
        if ($t -match 'Unity|生成') { [void]$targets.Add(@($h, $t)) }
    }
    $true
}
[W.U]::EnumWindows($cb, [IntPtr]::Zero) | Out-Null
foreach ($t in $targets) { 'found: ' + $t[0] + ' ' + $t[1] }
foreach ($t in $targets) {
    [W.U]::SetForegroundWindow($t[0]) | Out-Null
    Start-Sleep -Milliseconds 300
    [System.Windows.Forms.SendKeys]::SendWait('{ENTER}')
    Start-Sleep -Milliseconds 300
    'sent ENTER to ' + $t[1]
}

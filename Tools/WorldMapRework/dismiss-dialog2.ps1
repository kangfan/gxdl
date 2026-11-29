# 精确关闭标题为 生成完成 的 Unity 模态框：WM_KEYDOWN Enter / BM_CLICK。
$sig = @'
[DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string n);
[DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string n);
[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
[DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
'@
Add-Type -MemberDefinition $sig -Name U2 -Namespace W2
$dialog = [W2.U2]::FindWindow($null, '生成完成')
'dialog hwnd: ' + $dialog
if ($dialog -ne [IntPtr]::Zero) {
    # 直接向对话框投递 Enter（WM_KEYDOWN/WM_KEYUP VK_RETURN=0x0D）
    [W2.U2]::PostMessage($dialog, 0x100, [IntPtr]0xD, [IntPtr]0) | Out-Null
    Start-Sleep -Milliseconds 120
    [W2.U2]::PostMessage($dialog, 0x101, [IntPtr]0xD, [IntPtr]0) | Out-Null
    Start-Sleep -Milliseconds 300
    $still = [W2.U2]::FindWindow($null, '生成完成')
    'after enter, still open: ' + ($still -ne [IntPtr]::Zero)
    if ($still -ne [IntPtr]::Zero) {
        $btn = [W2.U2]::FindWindowEx($dialog, [IntPtr]::Zero, 'Button', '确定')
        'ok button: ' + $btn
        if ($btn -ne [IntPtr]::Zero) { [W2.U2]::PostMessage($btn, 0xF5, [IntPtr]::Zero, [IntPtr]::Zero) | Out-Null }  # BM_CLICK
        Start-Sleep -Milliseconds 300
        'after click, still open: ' + ([W2.U2]::FindWindow($null, '生成完成') -ne [IntPtr]::Zero)
    }
} else {
    'no dialog found'
}

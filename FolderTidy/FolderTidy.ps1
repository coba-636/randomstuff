# FolderTidy - sorts files in a folder into subfolders by type
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

$types = [ordered]@{
  "Images"    = ".jpg .jpeg .png .gif .bmp .webp .svg .ico .heic"
  "Videos"    = ".mp4 .mkv .avi .mov .wmv .webm"
  "Music"     = ".mp3 .wav .flac .aac .ogg .m4a"
  "Documents" = ".pdf .doc .docx .txt .rtf .odt .xls .xlsx .csv .ppt .pptx .md"
  "Archives"  = ".zip .rar .7z .tar .gz"
  "Programs"  = ".exe .msi .bat .cmd .ps1"
}

$form = New-Object Windows.Forms.Form
$form.Text = "FolderTidy"; $form.Size = New-Object Drawing.Size(460,320); $form.StartPosition = "CenterScreen"

$box = New-Object Windows.Forms.TextBox
$box.Location = "10,15"; $box.Width = 330; $box.Text = "$env:USERPROFILE\Downloads"
$browse = New-Object Windows.Forms.Button
$browse.Text = "Browse..."; $browse.Location = "350,13"
$browse.Add_Click({ $d = New-Object Windows.Forms.FolderBrowserDialog; if ($d.ShowDialog() -eq "OK") { $box.Text = $d.SelectedPath } })

$go = New-Object Windows.Forms.Button
$go.Text = "Tidy up!"; $go.Location = "10,45"; $go.Width = 415
$log = New-Object Windows.Forms.TextBox
$log.Multiline = $true; $log.ScrollBars = "Vertical"; $log.ReadOnly = $true
$log.Location = "10,80"; $log.Size = New-Object Drawing.Size(415,190)

$go.Add_Click({
  $dir = $box.Text
  if (-not (Test-Path $dir)) { [Windows.Forms.MessageBox]::Show("Folder not found."); return }
  $n = 0; $log.Clear()
  foreach ($f in Get-ChildItem -LiteralPath $dir -File) {
    $cat = "Other"
    foreach ($k in $types.Keys) { if (($types[$k] -split " ") -contains $f.Extension.ToLower()) { $cat = $k; break } }
    $dest = Join-Path $dir $cat
    New-Item -ItemType Directory -Path $dest -Force | Out-Null
    $target = Join-Path $dest $f.Name; $i = 1
    while (Test-Path -LiteralPath $target) { $target = Join-Path $dest ("{0} ({1}){2}" -f $f.BaseName, $i++, $f.Extension) }
    Move-Item -LiteralPath $f.FullName -Destination $target
    $log.AppendText("$($f.Name) -> $cat`r`n"); $n++
  }
  $log.AppendText("`r`nDone! Moved $n files.")
})

$form.Controls.AddRange(@($box,$browse,$go,$log))
[void]$form.ShowDialog()

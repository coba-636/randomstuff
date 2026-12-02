# PotatoQuiz - a very serious quiz. The "No" button does not want to be clicked.
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

$questions = @(
  "Are you secretly a potato?",
  "Do you agree that cats run the government?",
  "Is a hot dog a sandwich?",
  "Should I get a raise? (I am a PowerShell script)",
  "Do you smell like cheese right now?",
  "Will you give me a gold star?"
)
$taunts = @("Nope!", "Too slow!", "Nice try", "Can't catch me", "lol", "Not today", "Whoosh!", "Almost!")
$wins   = @("I KNEW IT.", "Correct answer. Obviously.", "Wise choice, friend.", "The council approves.", "Your answer has been saved forever.")

$form = New-Object Windows.Forms.Form
$form.Text = "Very Serious Quiz"; $form.ClientSize = New-Object Drawing.Size(500,350)
$form.StartPosition = "CenterScreen"; $form.BackColor = "LightYellow"; $form.FormBorderStyle = "FixedSingle"

$label = New-Object Windows.Forms.Label
$label.Font = New-Object Drawing.Font("Comic Sans MS", 16, [Drawing.FontStyle]::Bold)
$label.Size = New-Object Drawing.Size(480,80); $label.Location = "10,20"; $label.TextAlign = "MiddleCenter"

$yes = New-Object Windows.Forms.Button
$yes.Text = "Yes"; $yes.Size = New-Object Drawing.Size(100,45); $yes.BackColor = "LightGreen"
$yes.Font = New-Object Drawing.Font("Comic Sans MS", 12)

$no = New-Object Windows.Forms.Button
$no.Text = "No"; $no.Size = New-Object Drawing.Size(100,45); $no.BackColor = "LightCoral"
$no.Font = New-Object Drawing.Font("Comic Sans MS", 12)

$status = New-Object Windows.Forms.Label
$status.Size = New-Object Drawing.Size(480,30); $status.Location = "10,310"; $status.TextAlign = "MiddleCenter"
$status.Font = New-Object Drawing.Font("Comic Sans MS", 10, [Drawing.FontStyle]::Italic)

$script:q = 0; $script:dodges = 0
$rand = New-Object Random

function Next-Question {
  $label.Text = $questions[$script:q % $questions.Count]
  $yes.Size = New-Object Drawing.Size(100,45); $yes.Location = "110,170"
  $no.Location = "290,170"; $no.Text = "No"
}

# The No button runs away whenever the mouse gets close
$form.Add_MouseMove({
  $m = $form.PointToClient([Windows.Forms.Cursor]::Position)
  $cx = $no.Left + $no.Width / 2; $cy = $no.Top + $no.Height / 2
  if ([Math]::Abs($m.X - $cx) -lt 90 -and [Math]::Abs($m.Y - $cy) -lt 60) {
    do {
      $x = $rand.Next(0, $form.ClientSize.Width - $no.Width)
      $y = $rand.Next(100, $form.ClientSize.Height - $no.Height - 40)
    } while ([Math]::Abs($x - $m.X) -lt 150 -and [Math]::Abs($y - $m.Y) -lt 100)
    $no.Location = New-Object Drawing.Point($x, $y)
    $no.Text = $taunts[$rand.Next($taunts.Count)]
    $script:dodges++
    $status.Text = "The No button has dodged you $($script:dodges) times."
    # Yes button gets bigger and more tempting
    if ($yes.Width -lt 300) { $yes.Width += 10; $yes.Height += 4 }
  }
})
# If they somehow sneak onto it, flee anyway
$no.Add_MouseEnter({ $no.Location = New-Object Drawing.Point($rand.Next(0,400), $rand.Next(100,250)) })
$no.Add_Click({ [Windows.Forms.MessageBox]::Show("How did you... fine. I'm telling your mom.", "Cheater detected") })

$yes.Add_Click({
  [Windows.Forms.MessageBox]::Show($wins[$rand.Next($wins.Count)], "Result")
  $script:q++
  if ($script:q -ge $questions.Count) {
    [Windows.Forms.MessageBox]::Show("Quiz complete! Score: 100%.`nYou dodged-chased the No button $($script:dodges) times.`nYou are officially a certified potato.", "Congratulations!")
    $form.Close()
  } else { Next-Question }
})

$form.Add_FormClosing({
  if ($script:q -lt $questions.Count -and $_.CloseReason -eq "UserClosing") {
    $r = [Windows.Forms.MessageBox]::Show("Leaving already?? Are you SURE?", "Wait!", "YesNo")
    if ($r -eq "No") { $_.Cancel = $true }
  }
})

$form.Controls.AddRange(@($label,$yes,$no,$status))
Next-Question
[void]$form.ShowDialog()

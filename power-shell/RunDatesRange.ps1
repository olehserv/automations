param (
    [Parameter(Mandatory = $true)]
    [datetime]$FromDate,

    [Parameter(Mandatory = $true)]
    [datetime]$ToDate,

    [Parameter(Mandatory = $true)]
    [ValidateRange(1, 100)]
    [int]$MaxParallelProcesses
)

if ($FromDate -gt $ToDate)
{
    throw "'FromDate' cannot not be greater than 'ToDate'!"
    exit
}

function SpinLoading
{
    $spinnerItems = @(".....", "|.....", "||....", "|||...", "||||..", "|||||.", "||||||")

    foreach ($char in $spinnerItems)
    {
        Write-Host -NoNewline "Loading $char`r"
        Start-Sleep -Milliseconds 100
    }
}

#a list of running processes 
$runningProcessesDates = [System.Collections.ArrayList]::Synchronized((New-Object System.Collections.ArrayList))

# Loop through each day in the range and start report rendering process for each day
$currentDate = $FromDate
while ($currentDate -le $ToDate)
{
    $currentDateString = $currentDate.ToString('yyyyMMdd') #convert to format 'yyyyMMdd' to pass as argument
    
    $process = Start-Process -FilePath "AnyProcess.exe" -ArgumentList $currentDateString -WindowStyle Minimized -PassThru
    
    Write-Output "Process with Id '$($process.Id)' started for date '$currentDateString'"

    $runningProcessesDates.Add($currentDateString)
    
    $onProcessExitedEventAction = {
        Write-Host "Process for date '$($Event.MessageData.Date)' completed"
        $Event.MessageData.DatesCollection.Remove($Event.MessageData.Date)
    }
    
    $actionMessageData = new-object psobject -property @{ DatesCollection = $runningProcessesDates; Date = $currentDateString }
    Register-ObjectEvent -InputObject $process -EventName Exited -Action $onProcessExitedEventAction -MessageData $actionMessageData

    # If amount of parallel running processes reached maximum, wait for any to be finished
    while ($runningProcessesDates.Count -ge $MaxParallelProcesses)
    {
        SpinLoading
    }

    # Move to the next day
    $currentDate = $currentDate.AddDays(1)
}

# Wait for all others processes to finish
while($runningProcessesDates.Count -gt 0)
{
    SpinLoading
}
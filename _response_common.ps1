$ErrorActionPreference = "Stop"

function Write-Step {
    param([string]$Message)
    Write-Host ""
    Write-Host "==> $Message" -ForegroundColor Cyan
}

function Write-Info {
    param([string]$Message)
    Write-Host "[INFO] $Message" -ForegroundColor DarkCyan
}

function Write-Pass {
    param([string]$Message)
    Write-Host "[PASS] $Message" -ForegroundColor Green
}

function Write-Fail {
    param([string]$Message)
    throw "[FAIL] $Message"
}

function ConvertTo-PrettyJson {
    param([object]$Value)

    if ($null -eq $Value) {
        return "<null>"
    }

    if ($Value -is [string]) {
        return $Value
    }

    return ($Value | ConvertTo-Json -Depth 20)
}

function Invoke-ApiRequest {
    param(
        [Parameter(Mandatory = $true)][string]$Method,
        [Parameter(Mandatory = $true)][string]$Url,
        [hashtable]$Headers,
        [object]$Body
    )

    $requestParams = @{
        Method      = $Method
        Uri         = $Url
        ErrorAction = "Stop"
        UseBasicParsing = $true
    }

    if ($Headers) {
        $requestParams.Headers = $Headers
    }

    if ($PSBoundParameters.ContainsKey("Body")) {
        if ($Body -is [string]) {
            $json = $Body
        }
        else {
            $json = $Body | ConvertTo-Json -Depth 20
        }

        $requestParams.Body = $json
        $requestParams.ContentType = "application/json"
    }

    try {
        $response = Invoke-WebRequest @requestParams
        $statusCode = [int]$response.StatusCode
        $rawBody = $response.Content
    }
    catch {
        $webResponse = $_.Exception.Response
        if ($null -eq $webResponse) {
            throw
        }

        $statusCode = [int]$webResponse.StatusCode

        try {
            $stream = $webResponse.GetResponseStream()
            $reader = New-Object System.IO.StreamReader($stream)
            $rawBody = $reader.ReadToEnd()
            $reader.Dispose()
            $stream.Dispose()
        }
        catch {
            $rawBody = $_.Exception.Message
        }
    }

    $parsedBody = $null
    if (-not [string]::IsNullOrWhiteSpace($rawBody)) {
        try {
            $parsedBody = $rawBody | ConvertFrom-Json
        }
        catch {
            $parsedBody = $rawBody
        }
    }

    return [pscustomobject]@{
        Method     = $Method
        Url        = $Url
        StatusCode = $statusCode
        RawBody    = $rawBody
        Body       = $parsedBody
    }
}

function Write-ResponseDetail {
    param(
        [string]$Label,
        [Parameter(Mandatory = $true)]$Response
    )

    Write-Host "[$Label] Status: $($Response.StatusCode)" -ForegroundColor Yellow
    if (-not [string]::IsNullOrWhiteSpace($Response.RawBody)) {
        Write-Host (ConvertTo-PrettyJson -Value $Response.Body) -ForegroundColor DarkGray
    }
}

function Assert-StatusCode {
    param(
        [Parameter(Mandatory = $true)]$Response,
        [Parameter(Mandatory = $true)][int]$Expected,
        [string]$Context = "Request"
    )

    if ($Response.StatusCode -ne $Expected) {
        Write-Fail "$Context expected status $Expected but got $($Response.StatusCode). Body: $($Response.RawBody)"
    }
}

function Assert-True {
    param(
        [Parameter(Mandatory = $true)][bool]$Condition,
        [Parameter(Mandatory = $true)][string]$Message
    )

    if (-not $Condition) {
        Write-Fail $Message
    }
}

function Assert-Contains {
    param(
        [string]$Text,
        [string]$ExpectedFragment,
        [string]$Context = "Text assertion"
    )

    if ([string]::IsNullOrWhiteSpace($Text) -or $Text.IndexOf($ExpectedFragment, [System.StringComparison]::OrdinalIgnoreCase) -lt 0) {
        Write-Fail "$Context expected to contain '$ExpectedFragment'. Actual: $Text"
    }
}

function Get-ObjectValue {
    param(
        [Parameter(Mandatory = $true)]$Object,
        [Parameter(Mandatory = $true)][string[]]$Names
    )

    if ($null -eq $Object) {
        return $null
    }

    foreach ($name in $Names) {
        $property = $Object.PSObject.Properties | Where-Object { $_.Name -ieq $name } | Select-Object -First 1
        if ($property) {
            return $property.Value
        }
    }

    return $null
}

function New-TestUser {
    param([string]$Prefix = "smoke")

    $suffix = [guid]::NewGuid().ToString("N").Substring(0, 8)
    return [pscustomobject]@{
        FullName = "$Prefix User $suffix"
        Email    = "$Prefix.$suffix@example.com"
        Password = "Password123!"
    }
}

function Register-User {
    param(
        [string]$GatewayBaseUrl,
        [Parameter(Mandatory = $true)]$User
    )

    return Invoke-ApiRequest -Method "POST" -Url "$GatewayBaseUrl/api/auth/register" -Body @{
        fullName = $User.FullName
        email    = $User.Email
        password = $User.Password
    }
}

function Login-User {
    param(
        [string]$GatewayBaseUrl,
        [Parameter(Mandatory = $true)]$User
    )

    return Invoke-ApiRequest -Method "POST" -Url "$GatewayBaseUrl/api/auth/login" -Body @{
        email    = $User.Email
        password = $User.Password
    }
}

function Login-Admin {
    param(
        [string]$GatewayBaseUrl,
        [string]$Email,
        [string]$Password
    )

    return Invoke-ApiRequest -Method "POST" -Url "$GatewayBaseUrl/api/admin/auth/login" -Body @{
        email    = $Email
        password = $Password
    }
}

function Register-Admin {
    param(
        [string]$GatewayBaseUrl,
        [string]$FullName,
        [string]$Email,
        [string]$Password
    )

    return Invoke-ApiRequest -Method "POST" -Url "$GatewayBaseUrl/api/admin/auth/register" -Body @{
        fullName = $FullName
        email    = $Email
        password = $Password
    }
}

function Ensure-AdminHeaders {
    param(
        [string]$GatewayBaseUrl,
        [string]$FullName,
        [string]$Email,
        [string]$Password
    )

    $login = Login-Admin -GatewayBaseUrl $GatewayBaseUrl -Email $Email -Password $Password

    if ($login.StatusCode -eq 200) {
        return [pscustomobject]@{
            LoginResponse = $login
            Headers       = Get-BearerHeaders -Token (Get-AuthTokenFromResponse -Response $login -Context "Admin login")
            WasRegistered = $false
        }
    }

    if ($login.StatusCode -eq 401) {
        $register = Register-Admin -GatewayBaseUrl $GatewayBaseUrl -FullName $FullName -Email $Email -Password $Password

        if ($register.StatusCode -ne 201 -and $register.StatusCode -ne 409) {
            Write-Fail "Admin bootstrap failed. Register admin returned status $($register.StatusCode). Body: $($register.RawBody)"
        }

        $login = Login-Admin -GatewayBaseUrl $GatewayBaseUrl -Email $Email -Password $Password
        if ($login.StatusCode -ne 200) {
            Write-Fail "Admin bootstrap failed. Login still returned status $($login.StatusCode). Body: $($login.RawBody)"
        }

        return [pscustomobject]@{
            LoginResponse = $login
            Headers       = Get-BearerHeaders -Token (Get-AuthTokenFromResponse -Response $login -Context "Admin login after bootstrap")
            WasRegistered = $true
        }
    }

    Write-Fail "Unexpected admin login status $($login.StatusCode). Body: $($login.RawBody)"
}

function Get-AuthTokenFromResponse {
    param(
        [Parameter(Mandatory = $true)]$Response,
        [string]$Context = "Auth response"
    )

    $token = Get-ObjectValue -Object $Response.Body -Names @("token", "Token")
    if ([string]::IsNullOrWhiteSpace($token)) {
        Write-Fail "$Context did not return a token."
    }

    return [string]$token
}

function Get-BearerHeaders {
    param([string]$Token)

    return @{
        Authorization = "Bearer $Token"
    }
}

function Get-UserIdFromAuthResponse {
    param([Parameter(Mandatory = $true)]$Response)
    return [guid](Get-ObjectValue -Object $Response.Body -Names @("userId", "UserId"))
}

function New-AssessmentAnswerSet {
    param(
        [Parameter(Mandatory = $true)][array]$QuestionSet,
        [switch]$UseCorrectAnswers
    )

    $answers = @()

    foreach ($question in $QuestionSet) {
        $selectedOption = if ($UseCorrectAnswers) { $question.CorrectOption } else { $question.Options[0] }

        $answers += @{
            questionId       = $question.QuestionId
            selectedOptionId = $selectedOption.Id
        }
    }

    return $answers
}

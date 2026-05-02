$ErrorActionPreference = "Stop"
. "$PSScriptRoot\_response_common.ps1"

$baseUrl = "http://localhost:5000"
$identityBaseUrl = "http://localhost:5001"

Write-Step "Create fresh admin"
$adminUser = New-TestUser -Prefix "smokeadmin"
$adminRegister = Register-Admin -GatewayBaseUrl $baseUrl -FullName $adminUser.FullName -Email $adminUser.Email -Password $adminUser.Password
Write-ResponseDetail -Label "Register Admin" -Response $adminRegister
Assert-StatusCode -Response $adminRegister -Expected 201 -Context "Register smoke-test admin"
$adminHeaders = Get-BearerHeaders -Token (Get-AuthTokenFromResponse -Response $adminRegister -Context "Register smoke-test admin")
Write-Pass "Fresh admin created: $($adminUser.Email)"

Write-Step "Verify admin dashboard access"
$dashboard = Invoke-ApiRequest -Method "GET" -Url "$baseUrl/api/admin/auth/dashboard" -Headers $adminHeaders
Write-ResponseDetail -Label "Admin Dashboard" -Response $dashboard
Assert-StatusCode -Response $dashboard -Expected 200 -Context "Admin dashboard"
Write-Pass "Admin dashboard accessible"

Write-Step "Create assessment topic and questions for admin flow"
$topicSuffix = [guid]::NewGuid().ToString("N").Substring(0, 6)
$createTopic = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/assessments/topics" -Headers $adminHeaders -Body @{
    name        = "Admin Smoke Topic $topicSuffix"
    description = "Admin smoke flow topic $topicSuffix"
}
Write-ResponseDetail -Label "Create Topic" -Response $createTopic
Assert-StatusCode -Response $createTopic -Expected 201 -Context "Create admin assessment topic"
$topicId = [guid](Get-ObjectValue -Object $createTopic.Body -Names @("id", "Id"))

$questionSpecs = @(
    @{
        Text = "Which route handles candidate login?"
        DifficultyLevel = 1
        Options = @(
            @{ Text = "/api/auth/login"; IsCorrect = $true },
            @{ Text = "/api/subscriptions/login"; IsCorrect = $false }
        )
        CorrectText = "/api/auth/login"
    },
    @{
        Text = "How many free tests are allowed?"
        DifficultyLevel = 1
        Options = @(
            @{ Text = "2"; IsCorrect = $true },
            @{ Text = "3"; IsCorrect = $false }
        )
        CorrectText = "2"
    }
)

$createdQuestions = @()
foreach ($spec in $questionSpecs) {
    $createQuestion = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/assessments/questions" -Headers $adminHeaders -Body @{
        topicId         = $topicId
        text            = $spec.Text
        difficultyLevel = $spec.DifficultyLevel
        options         = $spec.Options
    }
    Write-ResponseDetail -Label "Create Question" -Response $createQuestion
    Assert-StatusCode -Response $createQuestion -Expected 201 -Context "Create admin assessment question"

    $createdQuestions += [pscustomobject]@{
        QuestionId    = [guid](Get-ObjectValue -Object $createQuestion.Body -Names @("id", "Id"))
        Options       = @((Get-ObjectValue -Object $createQuestion.Body -Names @("options", "Options")))
        CorrectOption = @((Get-ObjectValue -Object $createQuestion.Body -Names @("options", "Options")) | Where-Object { $_.Text -eq $spec.CorrectText })[0]
    }
}
Write-Pass "Assessment content created"

Write-Step "Register and login candidate user"
$candidate = New-TestUser -Prefix "candidateadmin"
$registerCandidate = Register-User -GatewayBaseUrl $baseUrl -User $candidate
Write-ResponseDetail -Label "Register Candidate" -Response $registerCandidate
Assert-StatusCode -Response $registerCandidate -Expected 201 -Context "Register candidate"
$candidateUserId = Get-UserIdFromAuthResponse -Response $registerCandidate
$candidateLogin = Login-User -GatewayBaseUrl $baseUrl -User $candidate
Write-ResponseDetail -Label "Login Candidate" -Response $candidateLogin
Assert-StatusCode -Response $candidateLogin -Expected 200 -Context "Login candidate"
$candidateHeaders = Get-BearerHeaders -Token (Get-AuthTokenFromResponse -Response $candidateLogin -Context "Candidate login")
Write-Pass "Candidate user ready"

Write-Step "Candidate uses 2 free assessments"
$attemptIds = @()
for ($i = 1; $i -le 2; $i++) {
    $startAttempt = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/assessments/attempts" -Headers $candidateHeaders -Body @{
        topicId = $topicId
        userId  = $candidateUserId
    }
    Write-ResponseDetail -Label "Start Attempt $i" -Response $startAttempt
    Assert-StatusCode -Response $startAttempt -Expected 201 -Context "Start attempt $i"
    $attemptId = [guid](Get-ObjectValue -Object $startAttempt.Body -Names @("attemptId", "AttemptId"))
    $attemptIds += $attemptId

    $submitAttempt = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/assessments/attempts/$attemptId/submit" -Headers $candidateHeaders -Body @{
        answers   = New-AssessmentAnswerSet -QuestionSet $createdQuestions -UseCorrectAnswers
        userEmail = $candidate.Email
        userName  = $candidate.FullName
    }
    Write-ResponseDetail -Label "Submit Attempt $i" -Response $submitAttempt
    Assert-StatusCode -Response $submitAttempt -Expected 200 -Context "Submit attempt $i"
}
Write-Pass "Candidate completed 2 free assessments"

Write-Step "Candidate is blocked on 3rd free assessment"
$blockedAttempt = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/assessments/attempts" -Headers $candidateHeaders -Body @{
    topicId = $topicId
    userId  = $candidateUserId
}
Write-ResponseDetail -Label "Blocked Third Attempt" -Response $blockedAttempt
Assert-StatusCode -Response $blockedAttempt -Expected 400 -Context "Candidate blocked third attempt"
Assert-Contains -Text $blockedAttempt.RawBody -ExpectedFragment "Free assessment limit reached" -Context "Third attempt block reason"
Write-Pass "3rd free assessment blocked"

Write-Step "Candidate pays premium subscription"
$plans = Invoke-ApiRequest -Method "GET" -Url "$baseUrl/api/subscriptions/plans"
Write-ResponseDetail -Label "Get Plans" -Response $plans
Assert-StatusCode -Response $plans -Expected 200 -Context "Get plans"
$premiumPlan = @($plans.Body | Where-Object { $_.Name -eq "Premium" })[0]
Assert-True -Condition ($null -ne $premiumPlan) -Message "Premium plan must exist."
$subscribe = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/subscriptions/subscribe" -Body @{
    userId   = $candidateUserId
    planId   = $premiumPlan.Id
    email    = $candidate.Email
    fullName = $candidate.FullName
}
Write-ResponseDetail -Label "Subscribe Premium" -Response $subscribe
Assert-StatusCode -Response $subscribe -Expected 201 -Context "Subscribe premium"
Write-Pass "Premium subscription created"

Write-Step "Candidate takes 3rd assessment after payment"
$startThird = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/assessments/attempts" -Headers $candidateHeaders -Body @{
    topicId = $topicId
    userId  = $candidateUserId
}
Write-ResponseDetail -Label "Start Third Paid Attempt" -Response $startThird
Assert-StatusCode -Response $startThird -Expected 201 -Context "Start third paid attempt"
$thirdAttemptId = [guid](Get-ObjectValue -Object $startThird.Body -Names @("attemptId", "AttemptId"))
$submitThird = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/assessments/attempts/$thirdAttemptId/submit" -Headers $candidateHeaders -Body @{
    answers   = New-AssessmentAnswerSet -QuestionSet $createdQuestions -UseCorrectAnswers
    userEmail = $candidate.Email
    userName  = $candidate.FullName
}
Write-ResponseDetail -Label "Submit Third Paid Attempt" -Response $submitThird
Assert-StatusCode -Response $submitThird -Expected 200 -Context "Submit third paid attempt"
Write-Pass "Candidate completed paid assessment"

Write-Step "Candidate takes interview and admin completes scoring"
$createSession = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/interviews/sessions" -Headers $candidateHeaders -Body @{
    userId      = $candidateUserId
    topicName   = "Admin reviewed interview"
    scheduledAt = [DateTime]::UtcNow.AddMinutes(10).ToString("o")
    questions   = @(
        @{ questionText = "Explain JWT authentication."; orderIndex = 1 },
        @{ questionText = "How do you approach flaky smoke tests?"; orderIndex = 2 }
    )
}
Write-ResponseDetail -Label "Create Interview Session" -Response $createSession
Assert-StatusCode -Response $createSession -Expected 201 -Context "Create interview session"
$sessionId = [guid](Get-ObjectValue -Object $createSession.Body -Names @("id", "Id"))
$sessionQuestions = @((Get-ObjectValue -Object $createSession.Body -Names @("questions", "Questions")))

foreach ($question in $sessionQuestions) {
    $submitResponse = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/interviews/sessions/$sessionId/responses" -Headers $candidateHeaders -Body @{
        questionId   = $question.Id
        responseText = "Candidate answer for '$($question.QuestionText)'."
    }
    Write-ResponseDetail -Label "Submit Interview Response" -Response $submitResponse
    Assert-StatusCode -Response $submitResponse -Expected 201 -Context "Submit interview response"
}

$feedback = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/interviews/sessions/$sessionId/feedback" -Headers $adminHeaders -Body @{
    overallRating = 5
    comments      = "Admin completed interview review."
}
Write-ResponseDetail -Label "Add Interview Feedback" -Response $feedback
Assert-StatusCode -Response $feedback -Expected 201 -Context "Admin add interview feedback"
Write-Pass "Interview completed and scored by admin"

Write-Step "Admin gives assessment score"
$assessmentResult = Invoke-ApiRequest -Method "GET" -Url "$baseUrl/api/assessments/attempts/$thirdAttemptId/result" -Headers $adminHeaders
Write-ResponseDetail -Label "Admin Get Assessment Result" -Response $assessmentResult
Assert-StatusCode -Response $assessmentResult -Expected 200 -Context "Admin get assessment score"
Assert-True -Condition ((Get-ObjectValue -Object $assessmentResult.Body -Names @("score", "Score")) -eq 2) -Message "Assessment score should be 2."
Write-Pass "Admin fetched assessment score"

Write-Step "Admin deactivates candidate user"
$deactivateUser = Invoke-ApiRequest -Method "POST" -Url "$identityBaseUrl/api/admin/users/$candidateUserId/deactivate" -Headers $adminHeaders
Write-ResponseDetail -Label "Deactivate Candidate" -Response $deactivateUser
Assert-StatusCode -Response $deactivateUser -Expected 200 -Context "Deactivate candidate"
$disabledLogin = Login-User -GatewayBaseUrl $baseUrl -User $candidate
Write-ResponseDetail -Label "Disabled Candidate Login" -Response $disabledLogin
Assert-StatusCode -Response $disabledLogin -Expected 401 -Context "Disabled candidate login"
Assert-Contains -Text $disabledLogin.RawBody -ExpectedFragment "deactivated" -Context "Disabled candidate login message"
Write-Pass "Deactivated user can no longer log in"

Write-Step "Admin promotes another user to admin role"
$promotedUser = New-TestUser -Prefix "promotedadmin"
$registerPromoted = Register-User -GatewayBaseUrl $baseUrl -User $promotedUser
Write-ResponseDetail -Label "Register Promotee" -Response $registerPromoted
Assert-StatusCode -Response $registerPromoted -Expected 201 -Context "Register promotee"
$promotedUserId = Get-UserIdFromAuthResponse -Response $registerPromoted
$promote = Invoke-ApiRequest -Method "POST" -Url "$identityBaseUrl/api/admin/users/$promotedUserId/promote" -Headers $adminHeaders
Write-ResponseDetail -Label "Promote User" -Response $promote
Assert-StatusCode -Response $promote -Expected 200 -Context "Promote user to admin"

$promotedLogin = Login-User -GatewayBaseUrl $baseUrl -User $promotedUser
Write-ResponseDetail -Label "Promoted User Login" -Response $promotedLogin
Assert-StatusCode -Response $promotedLogin -Expected 200 -Context "Promoted user login"
$promotedRoles = @((Get-ObjectValue -Object $promotedLogin.Body -Names @("roles", "Roles")))
Assert-True -Condition ($promotedRoles -contains "Admin") -Message "Promoted user should now have Admin role."
$promotedHeaders = Get-BearerHeaders -Token (Get-AuthTokenFromResponse -Response $promotedLogin -Context "Promoted user login")
$promotedDashboard = Invoke-ApiRequest -Method "GET" -Url "$baseUrl/api/admin/auth/dashboard" -Headers $promotedHeaders
Write-ResponseDetail -Label "Promoted User Dashboard" -Response $promotedDashboard
Assert-StatusCode -Response $promotedDashboard -Expected 200 -Context "Promoted user dashboard access"
Write-Pass "Promoted user can access admin dashboard"

Write-Host ""
Write-Host "Admin user smoke test completed successfully." -ForegroundColor Green

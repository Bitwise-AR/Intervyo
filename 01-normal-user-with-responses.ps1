$ErrorActionPreference = "Stop"
. "$PSScriptRoot\_response_common.ps1"

$baseUrl = "http://localhost:5000"

Write-Step "Create fresh admin for smoke-test setup"
$adminUser = New-TestUser -Prefix "smokeadmin"
$adminRegister = Register-Admin -GatewayBaseUrl $baseUrl -FullName $adminUser.FullName -Email $adminUser.Email -Password $adminUser.Password
Write-ResponseDetail -Label "Register Admin" -Response $adminRegister
Assert-StatusCode -Response $adminRegister -Expected 201 -Context "Register smoke-test admin"
$adminHeaders = Get-BearerHeaders -Token (Get-AuthTokenFromResponse -Response $adminRegister -Context "Register smoke-test admin")
Write-Pass "Fresh admin created: $($adminUser.Email)"

Write-Step "Create assessment topic and questions for this run"
$topicSuffix = [guid]::NewGuid().ToString("N").Substring(0, 6)
$topicName = "Smoke Topic $topicSuffix"
$createTopic = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/assessments/topics" -Headers $adminHeaders -Body @{
    name        = $topicName
    description = "Smoke assessment flow topic $topicSuffix"
}
Write-ResponseDetail -Label "Create Topic" -Response $createTopic
Assert-StatusCode -Response $createTopic -Expected 201 -Context "Create assessment topic"
$topicId = [guid](Get-ObjectValue -Object $createTopic.Body -Names @("id", "Id"))

$questionSpecs = @(
    @{
        Text = "What HTTP verb is typically used for registration?"
        DifficultyLevel = 1
        Options = @(
            @{ Text = "POST"; IsCorrect = $true },
            @{ Text = "GET"; IsCorrect = $false },
            @{ Text = "DELETE"; IsCorrect = $false }
        )
        CorrectText = "POST"
    },
    @{
        Text = "Which status code is returned when a resource is created?"
        DifficultyLevel = 1
        Options = @(
            @{ Text = "200"; IsCorrect = $false },
            @{ Text = "201"; IsCorrect = $true },
            @{ Text = "204"; IsCorrect = $false }
        )
        CorrectText = "201"
    },
    @{
        Text = "How many free assessment attempts are allowed before subscription?"
        DifficultyLevel = 1
        Options = @(
            @{ Text = "1"; IsCorrect = $false },
            @{ Text = "2"; IsCorrect = $true },
            @{ Text = "5"; IsCorrect = $false }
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
    Assert-StatusCode -Response $createQuestion -Expected 201 -Context "Create assessment question"

    $createdQuestions += [pscustomobject]@{
        QuestionId    = [guid](Get-ObjectValue -Object $createQuestion.Body -Names @("id", "Id"))
        Text          = Get-ObjectValue -Object $createQuestion.Body -Names @("text", "Text")
        Options       = @((Get-ObjectValue -Object $createQuestion.Body -Names @("options", "Options")))
        CorrectOption = @((Get-ObjectValue -Object $createQuestion.Body -Names @("options", "Options")) | Where-Object { $_.Text -eq $spec.CorrectText })[0]
    }
}
Assert-True -Condition ($createdQuestions.Count -eq 3) -Message "Expected 3 assessment questions to be created."
Write-Pass "Assessment topic and questions created"

Write-Step "Register normal user"
$user = New-TestUser -Prefix "normalverbose"
$register = Register-User -GatewayBaseUrl $baseUrl -User $user
Write-ResponseDetail -Label "Register User" -Response $register
Assert-StatusCode -Response $register -Expected 201 -Context "Register user"
$userId = Get-UserIdFromAuthResponse -Response $register
Write-Pass "User registered: $($user.Email)"

Write-Step "Login normal user"
$login = Login-User -GatewayBaseUrl $baseUrl -User $user
Write-ResponseDetail -Label "Login User" -Response $login
Assert-StatusCode -Response $login -Expected 200 -Context "Login user"
$token = Get-AuthTokenFromResponse -Response $login -Context "Login user"
$headers = Get-BearerHeaders -Token $token
Write-Pass "User login succeeded"

Write-Step "Fetch user profile"
$profile = Invoke-ApiRequest -Method "GET" -Url "$baseUrl/api/auth/profile" -Headers $headers
Write-ResponseDetail -Label "Get Profile" -Response $profile
Assert-StatusCode -Response $profile -Expected 200 -Context "Get profile"
Assert-True -Condition (([guid](Get-ObjectValue -Object $profile.Body -Names @("id", "Id"))) -eq $userId) -Message "Profile user id should match registered user."
Write-Pass "Profile fetched"

Write-Step "Assessment attempt 1"
$attempt1 = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/assessments/attempts" -Headers $headers -Body @{
    topicId = $topicId
    userId  = $userId
}
Write-ResponseDetail -Label "Start Assessment Attempt 1" -Response $attempt1
Assert-StatusCode -Response $attempt1 -Expected 201 -Context "Start assessment attempt 1"
$attempt1Id = [guid](Get-ObjectValue -Object $attempt1.Body -Names @("attemptId", "AttemptId"))
$submit1 = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/assessments/attempts/$attempt1Id/submit" -Headers $headers -Body @{
    answers   = New-AssessmentAnswerSet -QuestionSet $createdQuestions -UseCorrectAnswers
    userEmail = $user.Email
    userName  = $user.FullName
}
Write-ResponseDetail -Label "Submit Assessment Attempt 1" -Response $submit1
Assert-StatusCode -Response $submit1 -Expected 200 -Context "Submit assessment attempt 1"
Assert-True -Condition ((Get-ObjectValue -Object $submit1.Body -Names @("score", "Score")) -eq 3) -Message "Attempt 1 should score 3."
Write-Pass "Attempt 1 completed"

Write-Step "Assessment attempt 2"
$attempt2 = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/assessments/attempts" -Headers $headers -Body @{
    topicId = $topicId
    userId  = $userId
}
Write-ResponseDetail -Label "Start Assessment Attempt 2" -Response $attempt2
Assert-StatusCode -Response $attempt2 -Expected 201 -Context "Start assessment attempt 2"
$attempt2Id = [guid](Get-ObjectValue -Object $attempt2.Body -Names @("attemptId", "AttemptId"))
$submit2 = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/assessments/attempts/$attempt2Id/submit" -Headers $headers -Body @{
    answers   = New-AssessmentAnswerSet -QuestionSet $createdQuestions -UseCorrectAnswers
    userEmail = $user.Email
    userName  = $user.FullName
}
Write-ResponseDetail -Label "Submit Assessment Attempt 2" -Response $submit2
Assert-StatusCode -Response $submit2 -Expected 200 -Context "Submit assessment attempt 2"
Write-Pass "Attempt 2 completed"

Write-Step "3rd free assessment must fail"
$blockedAttempt = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/assessments/attempts" -Headers $headers -Body @{
    topicId = $topicId
    userId  = $userId
}
Write-ResponseDetail -Label "Blocked Third Attempt" -Response $blockedAttempt
Assert-StatusCode -Response $blockedAttempt -Expected 400 -Context "Blocked third assessment attempt"
Assert-Contains -Text $blockedAttempt.RawBody -ExpectedFragment "Free assessment limit reached" -Context "Blocked third assessment message"
Write-Pass "Third assessment correctly blocked before subscription"

Write-Step "User pays subscription using premium plan"
$plans = Invoke-ApiRequest -Method "GET" -Url "$baseUrl/api/subscriptions/plans"
Write-ResponseDetail -Label "Get Plans" -Response $plans
Assert-StatusCode -Response $plans -Expected 200 -Context "Get subscription plans"
$premiumPlan = @($plans.Body | Where-Object { $_.Name -eq "Premium" })[0]
Assert-True -Condition ($null -ne $premiumPlan) -Message "Premium plan must exist."
$subscribe = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/subscriptions/subscribe" -Body @{
    userId   = $userId
    planId   = $premiumPlan.Id
    email    = $user.Email
    fullName = $user.FullName
}
Write-ResponseDetail -Label "Subscribe Premium" -Response $subscribe
Assert-StatusCode -Response $subscribe -Expected 201 -Context "Subscribe premium"
Assert-True -Condition ([bool](Get-ObjectValue -Object $subscribe.Body -Names @("isActive", "IsActive"))) -Message "Premium subscription should be active."
Write-Pass "Premium subscription created"

Write-Step "Assessment again after subscription"
$attempt3 = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/assessments/attempts" -Headers $headers -Body @{
    topicId = $topicId
    userId  = $userId
}
Write-ResponseDetail -Label "Start Assessment Attempt 3" -Response $attempt3
Assert-StatusCode -Response $attempt3 -Expected 201 -Context "Start assessment attempt 3 after subscription"
$attempt3Id = [guid](Get-ObjectValue -Object $attempt3.Body -Names @("attemptId", "AttemptId"))
$submit3 = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/assessments/attempts/$attempt3Id/submit" -Headers $headers -Body @{
    answers   = New-AssessmentAnswerSet -QuestionSet $createdQuestions -UseCorrectAnswers
    userEmail = $user.Email
    userName  = $user.FullName
}
Write-ResponseDetail -Label "Submit Assessment Attempt 3" -Response $submit3
Assert-StatusCode -Response $submit3 -Expected 200 -Context "Submit assessment attempt 3"
Write-Pass "3rd assessment succeeded after subscription"

Write-Step "User checks assessment score"
$attempt3Result = Invoke-ApiRequest -Method "GET" -Url "$baseUrl/api/assessments/attempts/$attempt3Id/result" -Headers $headers
Write-ResponseDetail -Label "Get Assessment Result" -Response $attempt3Result
Assert-StatusCode -Response $attempt3Result -Expected 200 -Context "Get assessment result"
Assert-True -Condition ((Get-ObjectValue -Object $attempt3Result.Body -Names @("percentage", "Percentage")) -eq 100) -Message "Assessment percentage should be 100."
Write-Pass "Assessment score fetched"

Write-Step "User takes interview"
$createSession = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/interviews/sessions" -Headers $headers -Body @{
    userId      = $userId
    topicName   = $topicName
    scheduledAt = [DateTime]::UtcNow.AddMinutes(5).ToString("o")
    questions   = @(
        @{ questionText = "Tell me about a recent API integration you built."; orderIndex = 1 },
        @{ questionText = "How would you debug a failing smoke test in production?"; orderIndex = 2 }
    )
}
Write-ResponseDetail -Label "Create Interview Session" -Response $createSession
Assert-StatusCode -Response $createSession -Expected 201 -Context "Create interview session"
$sessionId = [guid](Get-ObjectValue -Object $createSession.Body -Names @("id", "Id"))
$sessionQuestions = @((Get-ObjectValue -Object $createSession.Body -Names @("questions", "Questions")))
Assert-True -Condition ($sessionQuestions.Count -eq 2) -Message "Interview should return 2 questions."

foreach ($question in $sessionQuestions) {
    $submitResponse = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/interviews/sessions/$sessionId/responses" -Headers $headers -Body @{
        questionId   = $question.Id
        responseText = "Smoke test response for question '$($question.QuestionText)'."
    }
    Write-ResponseDetail -Label "Submit Interview Response" -Response $submitResponse
    Assert-StatusCode -Response $submitResponse -Expected 201 -Context "Submit interview response"
}
Write-Pass "Interview responses submitted"

Write-Step "Admin scores the interview so user can view it"
$feedback = Invoke-ApiRequest -Method "POST" -Url "$baseUrl/api/interviews/sessions/$sessionId/feedback" -Headers $adminHeaders -Body @{
    overallRating = 5
    comments      = "Strong smoke-test interview performance."
}
Write-ResponseDetail -Label "Add Interview Feedback" -Response $feedback
Assert-StatusCode -Response $feedback -Expected 201 -Context "Add interview feedback"
Write-Pass "Interview feedback added"

Write-Step "User checks interview score"
$sessionResult = Invoke-ApiRequest -Method "GET" -Url "$baseUrl/api/interviews/sessions/$sessionId" -Headers $headers
Write-ResponseDetail -Label "Get Interview Session" -Response $sessionResult
Assert-StatusCode -Response $sessionResult -Expected 200 -Context "Get interview session"
$feedbackBody = Get-ObjectValue -Object $sessionResult.Body -Names @("feedback", "Feedback")
Assert-True -Condition ($null -ne $feedbackBody) -Message "Interview feedback should be present."
Assert-True -Condition ((Get-ObjectValue -Object $feedbackBody -Names @("overallRating", "OverallRating")) -eq 5) -Message "Interview rating should be 5."
Write-Pass "User can see interview score"

Write-Host ""
Write-Host "Normal user smoke test completed successfully." -ForegroundColor Green

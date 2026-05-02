import { Component, inject, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { InterviewService } from '../../core/services/interview.service';
import { AnalyticsService } from '../../core/services/analytics.service';
import { AuthService } from '../../core/services/auth.service';

export interface MockRole {
  id: string;
  name: string;
  icon: string;
  theme: 'lavender' | 'pink' | 'sand' | 'mint' | 'sky';
  difficulty: 'Easy' | 'Medium' | 'Hard';
  description: string;
  questions: string[];
}

interface EnvCheck {
  label: string;
  icon: string;
  status: 'pending' | 'checking' | 'pass' | 'fail';
  required: boolean;
}

const SEEDED_ROLES: MockRole[] = [
  {
    id: 'frontend-dev',
    name: 'Frontend Developer',
    icon: 'FD',
    theme: 'lavender',
    difficulty: 'Medium',
    description: 'HTML, CSS, JavaScript, Angular, React – test your front-end fundamentals and framework knowledge.',
    questions: [
      'Explain the difference between CSS Flexbox and Grid. When would you choose one over the other?',
      'What is the Virtual DOM and how does it improve performance in frameworks like React?',
      'Describe event delegation in JavaScript. Why is it useful?',
      'How do you optimize the performance of a single-page application?',
      'Explain the concept of Web Accessibility (a11y). What are ARIA attributes?'
    ]
  },
  {
    id: 'backend-dev',
    name: 'Backend Developer',
    icon: 'BD',
    theme: 'pink',
    difficulty: 'Medium',
    description: 'APIs, databases, authentication, and server architecture for .NET, Node.js, or Java backends.',
    questions: [
      'What is the difference between REST and GraphQL? When would you pick one over the other?',
      'Explain the concept of middleware in web frameworks like Express or ASP.NET Core.',
      'How do you handle database migrations in a production environment?',
      'Describe the difference between authentication and authorization. How do JWTs work?',
      'What strategies would you use to scale a backend service handling millions of requests per day?'
    ]
  },
  {
    id: 'fullstack-dev',
    name: 'Full-Stack Engineer',
    icon: 'FS',
    theme: 'sand',
    difficulty: 'Hard',
    description: 'End-to-end development covering frontend, backend, databases, and deployment pipelines.',
    questions: [
      'Walk me through how you would design and deploy a real-time chat application from scratch.',
      'How do you manage state across the frontend and backend in a full-stack application?',
      'Explain the concept of microservices architecture. What are its pros and cons?',
      'How would you implement CI/CD pipelines for a full-stack project?',
      'Describe how you would handle error logging and monitoring in a production full-stack app.'
    ]
  },
  {
    id: 'data-engineer',
    name: 'Data Engineer',
    icon: 'DE',
    theme: 'mint',
    difficulty: 'Hard',
    description: 'ETL pipelines, data warehousing, SQL optimization, and big-data technologies.',
    questions: [
      'What is the difference between OLTP and OLAP systems?',
      'Explain the ETL process. What tools have you used for data extraction and transformation?',
      'How would you design a data pipeline that processes terabytes of data daily?',
      'Describe normalization vs denormalization. When is each appropriate?',
      'What are the key differences between a data lake and a data warehouse?'
    ]
  },
  {
    id: 'devops-engineer',
    name: 'DevOps Engineer',
    icon: 'DO',
    theme: 'sky',
    difficulty: 'Medium',
    description: 'Docker, Kubernetes, CI/CD, infrastructure-as-code, and cloud services.',
    questions: [
      'Explain the difference between a container and a virtual machine.',
      'How does Kubernetes manage container orchestration? Explain Pods and Services.',
      'What is Infrastructure as Code (IaC)? Compare Terraform and CloudFormation.',
      'How would you set up a zero-downtime deployment strategy?',
      'Describe how you would implement monitoring and alerting for a cloud-based application.'
    ]
  },
  {
    id: 'qa-engineer',
    name: 'QA / Test Engineer',
    icon: 'QA',
    theme: 'lavender',
    difficulty: 'Easy',
    description: 'Test strategies, automation frameworks, bug reporting, and quality assurance best practices.',
    questions: [
      'Explain the difference between unit testing, integration testing, and end-to-end testing.',
      'What is test-driven development (TDD)? How does it benefit software quality?',
      'Describe your approach to writing automated tests for a web application.',
      'How do you handle flaky tests in a CI/CD pipeline?',
      'What metrics do you use to measure the effectiveness of a QA process?'
    ]
  }
];

@Component({
  selector: 'app-ai-interview',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './ai-interview.component.html',
  styleUrls: ['./ai-interview.component.css']
})
export class AiInterviewComponent implements OnInit, OnDestroy {
  interviewService = inject(InterviewService);
  analyticsService = inject(AnalyticsService);
  authService = inject(AuthService);
  router = inject(Router);

  // Catalog phase
  phase: 'catalog' | 'env-check' | 'interview' | 'feedback' = 'catalog';
  searchTerm = '';
  roles: MockRole[] = SEEDED_ROLES;

  // Environment checks
  envChecks: EnvCheck[] = [
    { label: 'Browser Compatibility', icon: 'browser', status: 'pending', required: true },
    { label: 'Fullscreen Support', icon: 'fullscreen', status: 'pending', required: true },
    { label: 'Camera Access', icon: 'camera', status: 'pending', required: false },
    { label: 'Microphone Access', icon: 'mic', status: 'pending', required: false },
    { label: 'Screen Resolution', icon: 'resolution', status: 'pending', required: true },
  ];
  envCheckComplete = false;
  envCheckAllPassed = false;
  private activeStreams: MediaStream[] = [];

  // Interview phase
  selectedRole: MockRole | null = null;
  questions: string[] = [];
  currentIndex = 0;
  isListening = false;
  currentAnswer = '';
  answers: { q: string; a: string }[] = [];
  warningCount = 0;
  maxWarnings = 3;
  warningMessage = '';
  autoSubmittingByProctor = false;
  private lastWarningAt = 0;

  // Timer
  timerSeconds = 300; // 5 minutes
  timerDisplay = '05:00';
  private timerInterval: any = null;

  // Feedback
  evaluation: any = null;
  feedbackLoading = false;

  ngOnInit() {}

  get filteredRoles(): MockRole[] {
    const term = this.searchTerm.trim().toLowerCase();
    if (!term) return this.roles;
    return this.roles.filter(r =>
      r.name.toLowerCase().includes(term) ||
      r.description.toLowerCase().includes(term) ||
      r.difficulty.toLowerCase().includes(term)
    );
  }

  startInterview(role: MockRole) {
    this.selectedRole = role;
    this.phase = 'env-check';
    this.runEnvironmentChecks();
  }

  // ─── Environment Checks ───────────────────────────────────────

  async runEnvironmentChecks() {
    this.envChecks.forEach(c => c.status = 'pending');
    this.cleanupStreams();

    // Browser compatibility
    this.envChecks[0].status = 'checking';
    await this.delay(400);
    this.envChecks[0].status = ('MediaDevices' in window || 'mediaDevices' in navigator) ? 'pass' : 'fail';

    // Fullscreen support
    this.envChecks[1].status = 'checking';
    await this.delay(400);
    this.envChecks[1].status = document.fullscreenEnabled ? 'pass' : 'fail';

    // Camera access
    this.envChecks[2].status = 'checking';
    try {
      const stream = await navigator.mediaDevices.getUserMedia({ video: true });
      this.activeStreams.push(stream);
      this.envChecks[2].status = 'pass';
    } catch {
      this.envChecks[2].status = 'fail';
    }

    // Microphone access
    this.envChecks[3].status = 'checking';
    try {
      const stream = await navigator.mediaDevices.getUserMedia({ audio: true });
      this.activeStreams.push(stream);
      this.envChecks[3].status = 'pass';
    } catch {
      this.envChecks[3].status = 'fail';
    }

    // Screen resolution
    this.envChecks[4].status = 'checking';
    await this.delay(300);
    this.envChecks[4].status = window.innerWidth >= 1024 ? 'pass' : 'fail';

    this.envCheckComplete = true;
    this.envCheckAllPassed = this.envChecks
      .filter(c => c.required)
      .every(c => c.status === 'pass');
  }

  private delay(ms: number) {
    return new Promise(resolve => setTimeout(resolve, ms));
  }

  private cleanupStreams() {
    this.activeStreams.forEach(stream => {
      stream.getTracks().forEach(track => track.stop());
    });
    this.activeStreams = [];
  }

  startRealInterview() {
    if (!this.selectedRole) return;
    this.questions = [...this.selectedRole.questions];
    this.currentIndex = 0;
    this.answers = [];
    this.currentAnswer = '';
    this.phase = 'interview';
    this.warningCount = 0;
    this.warningMessage = '';
    this.autoSubmittingByProctor = false;
    this.enterFullScreen();
    this.bindProctorEvents();
    this.resetTimer();
    this.startTimer();
  }

  // ─── Timer ───────────────────────────────────────────────
  private resetTimer() {
    this.clearTimer();
    this.timerSeconds = 300;
    this.updateTimerDisplay();
  }

  private startTimer() {
    this.clearTimer();
    this.timerInterval = setInterval(() => {
      if (this.timerSeconds > 0) {
        this.timerSeconds--;
        this.updateTimerDisplay();
      } else {
        this.submitAnswer(); // auto-submit when time runs out
      }
    }, 1000);
  }

  private clearTimer() {
    if (this.timerInterval) {
      clearInterval(this.timerInterval);
      this.timerInterval = null;
    }
  }

  private updateTimerDisplay() {
    const m = Math.floor(this.timerSeconds / 60);
    const s = this.timerSeconds % 60;
    this.timerDisplay = `${String(m).padStart(2, '0')}:${String(s).padStart(2, '0')}`;
  }

  get timerClass(): string {
    if (this.timerSeconds <= 30) return 'critical';
    if (this.timerSeconds <= 60) return 'warning';
    return '';
  }

  // ─── Speech ──────────────────────────────────────────────
  toggleListening() {
    if (this.isListening) {
      this.interviewService.stopListening();
      this.isListening = false;
    } else {
      this.isListening = true;
      this.interviewService.startListening((text, isFinal) => {
        this.currentAnswer = text;
        if (isFinal) {
          this.isListening = false;
        }
      });
    }
  }

  // ─── Answer flow ─────────────────────────────────────────
  submitAnswer() {
    this.clearTimer();
    this.interviewService.stopListening();
    this.isListening = false;

    this.answers.push({
      q: this.questions[this.currentIndex],
      a: this.currentAnswer || '(No answer provided)'
    });

    if (this.currentIndex < this.questions.length - 1) {
      this.currentIndex++;
      this.currentAnswer = '';
      this.resetTimer();
      this.startTimer();
    } else {
      this.finishInterview();
    }
  }

  skipQuestion() {
    this.currentAnswer = '';
    this.submitAnswer();
  }

  private finishInterview() {
    this.unbindProctorEvents();
    if (document.fullscreenElement) {
        document.exitFullscreen().catch(() => {});
    }
    this.phase = 'feedback';
    this.feedbackLoading = true;

    this.interviewService.evaluateAnswersWithGemini(this.answers).subscribe({
      next: (evalData) => {
        this.evaluation = evalData;
        this.saveInterviewHistory(evalData);
        this.feedbackLoading = false;
      },
      error: () => {
        this.feedbackLoading = false;
        this.evaluation = {
          overallRating: 'N/A',
          feedbackSummary: 'Could not generate AI feedback. Please check the Gemini API key.',
          detailedFeedback: ['Evaluation service unavailable.']
        };
      }
    });
  }

  retryInterview() {
    if (this.selectedRole) {
      this.startInterview(this.selectedRole);
    }
  }

  goBack() {
    this.clearTimer();
    this.interviewService.stopListening();
    this.unbindProctorEvents();
    this.cleanupStreams();
    if (document.fullscreenElement) {
        document.exitFullscreen().catch(() => {});
    }
    this.phase = 'catalog';
    this.selectedRole = null;
    this.evaluation = null;
  }

  ngOnDestroy() {
    this.clearTimer();
    this.interviewService.stopListening();
    this.unbindProctorEvents();
    this.cleanupStreams();
    if (document.fullscreenElement) {
        document.exitFullscreen().catch(() => {});
    }
  }

  private saveInterviewHistory(evalData: any) {
    const rating = Number(evalData.overallRating || evalData.overallScore || 0);
    const item = {
      id: `interview_${Date.now()}`,
      kind: 'interview',
      userId: this.authService.getCurrentUserSnapshot()?.id,
      title: this.selectedRole?.name || 'Mock Interview',
      date: new Date().toISOString(),
      score: Number.isFinite(rating) ? rating : 0,
      summary: this.autoSubmittingByProctor
        ? `${evalData.feedbackSummary || evalData.summary || 'AI feedback generated.'} Auto-submitted after ${this.warningCount} proctor warnings.`
        : evalData.feedbackSummary || evalData.summary || 'AI feedback generated.',
      details: [
        ...(evalData.detailedFeedback || evalData.aspects || ['Reviewed']),
        ...(this.warningCount ? [`${this.warningCount} proctor warning${this.warningCount === 1 ? '' : 's'} recorded`] : []),
        ...(this.autoSubmittingByProctor ? ['Automatically submitted after repeated focus violations.'] : [])
      ],
      proctorWarnings: this.warningCount,
      autoSubmittedByProctor: this.autoSubmittingByProctor
    };
    const key = `mockmasterHistory:${item.userId || 'anonymous'}`;
    const existing = JSON.parse(localStorage.getItem(key) || '[]');
    localStorage.setItem(key, JSON.stringify([item, ...existing].slice(0, 20)));

    const user = this.authService.getCurrentUserSnapshot();
    if (user?.id && this.warningCount) {
      this.analyticsService.logActivity({
        userId: user.id,
        activityType: this.autoSubmittingByProctor ? 'ProctorAutoSubmit' : 'ProctorWarning',
        description: `${this.selectedRole?.name || 'Mock interview'} ${this.autoSubmittingByProctor ? 'auto-submitted' : 'completed'} with ${this.warningCount} proctor warning${this.warningCount === 1 ? '' : 's'}.`
      }).subscribe({ error: () => undefined });
    }
  }

  private enterFullScreen() {
    if (!document.fullscreenElement) {
      document.documentElement.requestFullscreen?.().catch(() => {
        this.issueWarning('Full-screen mode was not enabled.');
      });
    }
  }

  private bindProctorEvents() {
    document.addEventListener('visibilitychange', this.handleVisibilityChange);
    document.addEventListener('fullscreenchange', this.handleFullscreenChange);
    window.addEventListener('blur', this.handleWindowBlur);
    window.addEventListener('keydown', this.handleKeydown, true);
  }

  private unbindProctorEvents() {
    document.removeEventListener('visibilitychange', this.handleVisibilityChange);
    document.removeEventListener('fullscreenchange', this.handleFullscreenChange);
    window.removeEventListener('blur', this.handleWindowBlur);
    window.removeEventListener('keydown', this.handleKeydown, true);
  }

  private handleVisibilityChange = () => {
    if (document.hidden) {
      this.issueWarning('Switching tabs or windows is not allowed during an interview.');
    }
  };

  private handleFullscreenChange = () => {
    if (!document.fullscreenElement && this.phase === 'interview') {
      this.issueWarning('Exiting full-screen mode is not allowed.');
    }
  };

  private handleWindowBlur = () => {
    if (this.phase === 'interview') {
      this.issueWarning('The interview window lost focus.');
    }
  };

  private handleKeydown = (event: KeyboardEvent) => {
    if (event.altKey || event.metaKey || event.key === 'F11' || event.key === 'Escape') {
      this.issueWarning('Restricted keyboard action detected.');
    }
  };

  private issueWarning(reason: string) {
    if (this.phase !== 'interview' || this.feedbackLoading) {
      return;
    }

    const now = Date.now();
    if (now - this.lastWarningAt < 1200) {
      return;
    }
    this.lastWarningAt = now;
    this.warningCount = Math.min(this.warningCount + 1, this.maxWarnings);
    this.warningMessage = `${reason} Warning ${this.warningCount} of ${this.maxWarnings}.`;

    const user = this.authService.getCurrentUserSnapshot();
    if (user?.id) {
      this.analyticsService.logActivity({
        userId: user.id,
        activityType: 'ProctorWarning',
        description: `${reason} ${this.selectedRole?.name || 'Mock interview'}. Warning ${this.warningCount}/${this.maxWarnings}.`
      }).subscribe({ error: () => undefined });
    }

    if (this.warningCount >= this.maxWarnings) {
      this.autoSubmittingByProctor = true;
      this.autoSubmitInterview();
      return;
    }

    setTimeout(() => this.enterFullScreen(), 250);
  }

  private autoSubmitInterview() {
    this.clearTimer();
    this.interviewService.stopListening();
    this.isListening = false;

    const answeredQuestions = new Set(this.answers.map(answer => answer.q));
    const currentQuestion = this.questions[this.currentIndex];
    if (currentQuestion && !answeredQuestions.has(currentQuestion)) {
      this.answers.push({
        q: currentQuestion,
        a: this.currentAnswer || '(Auto-submitted after repeated focus violations)'
      });
      answeredQuestions.add(currentQuestion);
    }

    this.questions.forEach(question => {
      if (!answeredQuestions.has(question)) {
        this.answers.push({
          q: question,
          a: '(Auto-submitted before this question was answered)'
        });
      }
    });

    this.finishInterview();
  }
}

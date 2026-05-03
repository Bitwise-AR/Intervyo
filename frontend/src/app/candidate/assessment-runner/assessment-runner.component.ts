import { Component, inject, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { AssessmentService, Question } from '../../core/services/assessment.service';
import { AuthService } from '../../core/services/auth.service';
import { AnalyticsService } from '../../core/services/analytics.service';

type Phase = 'env-check' | 'running';

interface EnvCheck {
  label: string;
  icon: string;
  status: 'pending' | 'checking' | 'pass' | 'fail';
  required: boolean;
}

@Component({
  selector: 'app-assessment-runner',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './assessment-runner.component.html',
  styleUrls: ['./assessment-runner.component.css']
})
export class AssessmentRunnerComponent implements OnInit, OnDestroy {
  route = inject(ActivatedRoute);
  router = inject(Router);
  assessmentService = inject(AssessmentService);
  authService = inject(AuthService);
  analyticsService = inject(AnalyticsService);

  // Phase management
  phase: Phase = 'env-check';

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

  // Assessment state
  attemptId = '';
  topicId = '';
  questions: Question[] = [];
  currentIndex = 0;
  answers: { [questionId: string]: string } = {};
  skippedQuestions = new Set<string>();
  loading = true;
  submitting = false;

  // Timer
  timeLeft = 600; // 10 minutes
  timerInterval: any;

  // Custom Test
  isCustomTest = false;
  customTestRole = '';
  customTestSkills = '';
  customTestCount = 5;

  // Proctoring
  warningCount = 0;
  maxWarnings = 3;
  warningMessage = '';
  autoSubmittingByProctor = false;
  private lastWarningAt = 0;
  private activeStreams: MediaStream[] = [];
  showSubmitConfirm = false;

  // Question nav panel
  navPanelOpen = true;

  ngOnInit() {
    this.attemptId = this.route.snapshot.paramMap.get('id') || '';
    if (this.attemptId === 'custom') {
      this.isCustomTest = true;
      this.customTestRole = this.route.snapshot.queryParamMap.get('role') || '';
      this.customTestSkills = this.route.snapshot.queryParamMap.get('skills') || '';
      this.customTestCount = parseInt(this.route.snapshot.queryParamMap.get('count') || '5', 10);
      
      this.envChecks.push({ label: 'Generating Questions with AI', icon: 'ai', status: 'pending', required: true });
    } else {
      this.topicId = this.route.snapshot.queryParamMap.get('topic') || '';
    }
    this.runEnvironmentChecks();
  }

  // ─── Environment Checks ───────────────────────────────────────

  async runEnvironmentChecks() {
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

    if (this.isCustomTest) {
      const aiCheck = this.envChecks.find(c => c.label === 'Generating Questions with AI');
      if (aiCheck) aiCheck.status = 'checking';
      
      const user = this.authService.getCurrentUserSnapshot();
      if (!user?.id) {
          if (aiCheck) aiCheck.status = 'fail';
      } else {
          try {
             console.log('Generating custom assessment questions for:', this.customTestRole);
             const res = await new Promise<any>((resolve, reject) => {
                 this.assessmentService.generateCustomAssessment({
                     targetRole: this.customTestRole,
                     skills: this.customTestSkills,
                     numberOfQuestions: this.customTestCount,
                     userId: user.id
                 }).subscribe({
                     next: resolve,
                     error: (err) => {
                         console.error('Custom assessment generation failed:', err);
                         reject(err);
                     }
                 });
             });
             
             console.log('Questions generated successfully:', res.questions?.length);
             this.attemptId = res.attemptId;
             this.questions = res.questions;
             if (aiCheck) aiCheck.status = 'pass';
          } catch(err) {
             if (aiCheck) aiCheck.status = 'fail';
          }
      }
    }

    this.envCheckComplete = true;
    this.envCheckAllPassed = this.envChecks
      .filter(c => c.required)
      .every(c => c.status === 'pass');
  }

  private delay(ms: number) {
    return new Promise(resolve => setTimeout(resolve, ms));
  }

  startAssessment() {
    this.phase = 'running';
    this.loadQuestions();
  }

  // ─── Question Loading ─────────────────────────────────────────

  private loadQuestions() {
    if (this.isCustomTest && this.questions.length > 0) {
        this.loading = false;
        this.enterFullScreen();
        this.bindProctorEvents();
        this.startTimer();
        return;
    }

    this.loading = true;
    this.assessmentService.getQuestionsByTopic(this.topicId).subscribe({
      next: (questions) => {
        this.questions = questions;
        this.loading = false;
        this.enterFullScreen();
        this.bindProctorEvents();
        this.startTimer();
      },
      error: () => {
        this.loading = false;
      }
    });
  }

  // ─── Timer ────────────────────────────────────────────────────

  startTimer() {
    this.timerInterval = setInterval(() => {
      if (this.timeLeft > 0) {
        this.timeLeft--;
      } else {
        this.submitAssessment();
      }
    }, 1000);
  }

  get formattedTime(): string {
    const min = Math.floor(this.timeLeft / 60);
    const sec = this.timeLeft % 60;
    return `${min.toString().padStart(2, '0')}:${sec.toString().padStart(2, '0')}`;
  }

  get timerPercentage(): number {
    return (this.timeLeft / 600) * 100;
  }

  get progressPercentage(): number {
    return Math.round(((this.currentIndex + 1) / this.questions.length) * 100);
  }

  // ─── Question Navigation ──────────────────────────────────────

  selectOption(optionId: string) {
    const currentQ = this.questions[this.currentIndex];
    this.answers[currentQ.id] = optionId;
    // Remove from skipped if answered
    this.skippedQuestions.delete(currentQ.id);
  }

  nextQuestion() {
    if (this.currentIndex < this.questions.length - 1) {
      this.currentIndex++;
    }
  }

  prevQuestion() {
    if (this.currentIndex > 0) {
      this.currentIndex--;
    }
  }

  skipQuestion() {
    const currentQ = this.questions[this.currentIndex];
    if (!this.answers[currentQ.id]) {
      this.skippedQuestions.add(currentQ.id);
    }
    if (this.currentIndex < this.questions.length - 1) {
      this.currentIndex++;
    }
  }

  goToQuestion(index: number) {
    if (index >= 0 && index < this.questions.length) {
      this.currentIndex = index;
    }
  }

  getQuestionStatus(index: number): string {
    if (index === this.currentIndex) return 'current';
    const q = this.questions[index];
    if (this.answers[q.id]) return 'answered';
    if (this.skippedQuestions.has(q.id)) return 'skipped';
    return 'unanswered';
  }

  get answeredCount(): number {
    return Object.keys(this.answers).length;
  }

  get skippedCount(): number {
    return this.skippedQuestions.size;
  }

  toggleNavPanel() {
    this.navPanelOpen = !this.navPanelOpen;
  }

  // ─── Submit ───────────────────────────────────────────────────

  confirmAndSubmit() {
    this.showSubmitConfirm = true;
  }

  cancelSubmit() {
    this.showSubmitConfirm = false;
  }

  finalSubmit() {
    this.showSubmitConfirm = false;
    this.submitAssessment();
  }

  submitAssessment() {
    if (this.submitting) return;

    this.submitting = true;
    clearInterval(this.timerInterval);

    const user = this.authService.getCurrentUserSnapshot();
    const formattedAnswers = Object.keys(this.answers).map(qId => ({
      questionId: qId,
      selectedOptionId: this.answers[qId]
    }));

    this.assessmentService.submitAttempt(this.attemptId, {
      answers: formattedAnswers,
      userEmail: user?.email || '',
      userName: user?.fullName || '',
      proctorWarnings: this.warningCount,
      autoSubmittedByProctor: this.autoSubmittingByProctor,
      proctorNotes: this.warningCount
        ? `${this.warningCount} focus/full-screen warning${this.warningCount === 1 ? '' : 's'} recorded during this assessment.`
        : ''
    }).subscribe({
      next: (result: any) => {
        this.saveAssessmentHistory(result);
        this.recordAnalytics(user, result, () => {
          this.submitting = false;
          this.router.navigate(['/candidate/history']);
        });
      },
      error: () => this.submitting = false
    });
  }

  ngOnDestroy() {
    if (this.timerInterval) clearInterval(this.timerInterval);
    this.unbindProctorEvents();
    this.cleanupStreams();
    if (document.fullscreenElement) {
        document.exitFullscreen().catch(() => {});
    }
  }

  private cleanupStreams() {
    this.activeStreams.forEach(stream => {
      stream.getTracks().forEach(track => track.stop());
    });
    this.activeStreams = [];
  }

  // ─── Analytics & History ──────────────────────────────────────

  private recordAnalytics(user: any, result: any, done: () => void) {
    if (!user?.id || !result) { done(); return; }

    const topicName = result.topicName || 'Assessment';
    const percentage = Number(result.percentage || 0);

    forkJoin([
      this.analyticsService.recordAttempt({
        userId: user.id, topicName, scorePercentage: percentage
      }).pipe(catchError(() => of(null))),
      this.analyticsService.logActivity({
        userId: user.id,
        activityType: this.autoSubmittingByProctor ? 'ProctorAutoSubmit' : 'QuizCompleted',
        description: this.autoSubmittingByProctor
          ? `${topicName} auto-submitted after ${this.warningCount} proctor warnings.`
          : `${topicName} completed with ${Math.round(percentage)}%${this.warningCount ? ` and ${this.warningCount} proctor warning${this.warningCount === 1 ? '' : 's'}` : ''}`
      }).pipe(catchError(() => of(null)))
    ]).subscribe({ next: done, error: done });
  }

  private saveAssessmentHistory(result: any) {
    if (!result) return;

    const percentage = Number(result.percentage || 0);
    const score = Number(result.score || 0);
    const totalQuestions = Number(result.totalQuestions || this.questions.length || 0);
    const item = {
      id: `assessment-${result.attemptId || Date.now()}`,
      kind: 'assessment',
      userId: result.userId || this.authService.getCurrentUserSnapshot()?.id,
      title: result.topicName || 'Assessment',
      date: result.completedAt || new Date().toISOString(),
      score: Math.round(percentage),
      summary: this.autoSubmittingByProctor
        ? `${score} of ${totalQuestions} correct (${Math.round(percentage)}%). Auto-submitted after ${this.warningCount} proctor warnings.`
        : `${score} of ${totalQuestions} correct (${Math.round(percentage)}%).`,
      details: [
        `${totalQuestions} questions attempted`,
        `${score} correct answers`,
        ...(this.warningCount ? [`${this.warningCount} proctor warning${this.warningCount === 1 ? '' : 's'} recorded`] : []),
        ...(this.autoSubmittingByProctor ? ['Automatically submitted after repeated focus violations.'] : []),
        percentage >= 70 ? 'Strong result. Keep practicing for consistency.' : 'Review the topic and try another attempt.'
      ],
      proctorWarnings: this.warningCount,
      autoSubmittedByProctor: this.autoSubmittingByProctor
    };

    try {
      const userId = item.userId || 'anonymous';
      const key = `IntervyoHistory:${userId}`;
      const existing = JSON.parse(localStorage.getItem(key) || '[]');
      const withoutDuplicate = existing.filter((entry: any) => entry.id !== item.id);
      localStorage.setItem(key, JSON.stringify([item, ...withoutDuplicate].slice(0, 50)));
    } catch {
      localStorage.setItem(`IntervyoHistory:${item.userId || 'anonymous'}`, JSON.stringify([item]));
    }
  }

  // ─── Proctoring ───────────────────────────────────────────────

  private enterFullScreen() {
    const target = document.documentElement;
    if (!document.fullscreenElement && target.requestFullscreen) {
      target.requestFullscreen().catch(() => {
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
      this.issueWarning('Switching tabs or windows is not allowed during an assessment.');
    }
  };

  private handleFullscreenChange = () => {
    if (!document.fullscreenElement && !this.submitting) {
      this.issueWarning('Exiting full-screen mode is not allowed.');
    }
  };

  private handleWindowBlur = () => {
    if (!this.submitting) {
      this.issueWarning('The assessment window lost focus.');
    }
  };

  private handleKeydown = (event: KeyboardEvent) => {
    if (event.altKey || event.metaKey || event.key === 'F11' || event.key === 'Escape') {
      this.issueWarning('Restricted keyboard action detected.');
    }
  };

  private issueWarning(reason: string) {
    if (this.submitting || this.loading) return;

    const now = Date.now();
    if (now - this.lastWarningAt < 1200) return;
    this.lastWarningAt = now;

    this.warningCount = Math.min(this.warningCount + 1, this.maxWarnings);
    this.warningMessage = `${reason} Warning ${this.warningCount} of ${this.maxWarnings}.`;

    const user = this.authService.getCurrentUserSnapshot();
    if (user?.id) {
      this.analyticsService.logActivity({
        userId: user.id,
        activityType: 'ProctorWarning',
        description: `${reason} Assessment attempt ${this.attemptId}. Warning ${this.warningCount}/${this.maxWarnings}.`
      }).subscribe({ error: () => undefined });
    }

    if (this.warningCount >= this.maxWarnings) {
      this.autoSubmittingByProctor = true;
      this.submitAssessment();
      return;
    }

    setTimeout(() => this.enterFullScreen(), 250);
  }
}

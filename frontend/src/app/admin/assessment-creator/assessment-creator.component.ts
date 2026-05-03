import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterLink, Router } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { AssessmentService } from '../../core/services/assessment.service';
import { forkJoin, of } from 'rxjs';
import * as Papa from 'papaparse';

@Component({
  selector: 'app-assessment-creator',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './assessment-creator.component.html',
  styleUrls: ['./assessment-creator.component.css']
})
export class AssessmentCreatorComponent {
  assessmentService = inject(AssessmentService);
  route = inject(ActivatedRoute);
  router = inject(Router);

  topicId = '';
  editMode = false;
  existingQuestionCount = 0;
  removedQuestionIds: string[] = [];
  topicName = '';
  topicDescription = '';
  loading = false;
  csvError = '';
  
  questions: any[] = [
    { text: '', difficultyLevel: 1, options: [{ text: '', isCorrect: true }, { text: '', isCorrect: false }] }
  ];

  onCsvUpload(event: any) {
    const file = event.target.files?.[0];
    if (!file) return;

    this.csvError = '';
    
    Papa.parse(file, {
      skipEmptyLines: true,
      complete: (results) => {
        const parsedQuestions: any[] = [];
        let hasError = false;

        const rows = results.data as any[][];
        if (rows.length > 0 && String(rows[0][0]).toLowerCase().includes('question')) {
          rows.shift();
        }

        for (const rowData of rows) {
          try {
            if (!rowData || rowData.length < 7) {
              continue; // Skip invalid rows
            }

            const text = String(rowData[0] || '').trim();
            const diff = parseInt(rowData[1], 10) || 1;
            
            const options: any[] = [];
            for (let i = 0; i < 4; i++) {
              const optText = String(rowData[2 + i] || '').trim();
              if (optText !== '') {
                options.push({ text: optText, isCorrect: false });
              }
            }
            
            const correctIndex = parseInt(rowData[6], 10) - 1;
            if (options[correctIndex]) {
              options[correctIndex].isCorrect = true;
            } else if (options.length > 0) {
              options[0].isCorrect = true;
            }

            if (text !== '' && options.length >= 2) {
              parsedQuestions.push({
                text: text,
                difficultyLevel: Math.max(1, Math.min(3, diff)), // clamp difficulty
                options: options
              });
            } else {
               hasError = true;
            }
          } catch(e) {
             hasError = true;
          }
        }

        if (parsedQuestions.length > 0) {
          if (this.questions.length === 1 && !this.questions[0].text.trim()) {
            this.questions = parsedQuestions;
          } else {
            this.questions = [...this.questions, ...parsedQuestions];
          }
        } else {
           this.csvError = 'No valid questions found in the CSV.';
        }

        if (hasError && !this.csvError) {
          this.csvError = 'Some rows were skipped due to invalid format.';
        }
        
        event.target.value = '';
      },
      error: (error) => {
        this.csvError = 'Failed to parse CSV: ' + error.message;
        event.target.value = '';
      }
    });
  }

  constructor() {
    this.topicId = this.route.snapshot.paramMap.get('id') || '';
    this.editMode = !!this.topicId;

    if (this.editMode) {
      this.loading = true;
      this.assessmentService.getTopic(this.topicId).subscribe({
        next: topic => {
          this.topicName = topic.name;
          this.topicDescription = topic.description;
          this.assessmentService.getQuestionsByTopic(this.topicId).subscribe({
            next: questions => {
              this.existingQuestionCount = questions.length;
              this.questions = questions.length
                ? questions.map(question => ({
                    id: question.id,
                    text: question.text,
                    difficultyLevel: question.difficultyLevel,
                    options: question.options?.length
                      ? question.options.map(option => ({ id: option.id, text: option.text, isCorrect: !!option.isCorrect }))
                      : [{ text: '', isCorrect: true }, { text: '', isCorrect: false }]
                  }))
                : this.questions;
              this.loading = false;
            },
            error: () => {
              this.loading = false;
            }
          });
        },
        error: () => {
          this.loading = false;
          alert('Assessment could not be loaded.');
          this.router.navigate(['/admin/assessments']);
        }
      });
    }
  }

  addQuestion() {
    this.questions.push(
      { text: '', difficultyLevel: 1, options: [{ text: '', isCorrect: true }, { text: '', isCorrect: false }] }
    );
  }

  addOption(qIndex: number) {
    this.questions[qIndex].options.push({ text: '', isCorrect: false });
  }

  setCorrect(qIndex: number, optIndex: number) {
    this.questions[qIndex].options.forEach((opt: any) => opt.isCorrect = false);
    this.questions[qIndex].options[optIndex].isCorrect = true;
  }

  removeQuestion(index: number) {
    const [removed] = this.questions.splice(index, 1);
    if (removed?.id) {
      this.removedQuestionIds.push(removed.id);
    }
  }

  saveAssessment() {
    if (!this.topicName) {
      alert("Please provide a topic name.");
      return;
    }
    this.loading = true;

    if (this.editMode) {
      this.assessmentService.updateTopic(this.topicId, { name: this.topicName, description: this.topicDescription }).subscribe({
        next: () => {
          const operations = [
            ...this.removedQuestionIds.map(questionId => this.assessmentService.deleteQuestion(questionId)),
            ...this.getValidQuestions().map(question => {
              const payload = {
              topicId: this.topicId,
              text: question.text,
              difficultyLevel: question.difficultyLevel,
              options: question.options
                .filter((option: any) => option.text?.trim())
                .map((option: any) => ({ text: option.text, isCorrect: option.isCorrect }))
              };

              return question.id
                ? this.assessmentService.updateQuestion(question.id, payload)
                : this.assessmentService.createQuestion(payload);
            })
          ];

          (operations.length ? forkJoin(operations) : of([])).subscribe({
            next: () => {
              this.recordAdminActivity('Assessment updated', this.topicName, 'assessment');
              this.loading = false;
              alert("Assessment updated successfully.");
              this.router.navigate(['/admin/assessments']);
            },
            error: () => {
              this.loading = false;
              alert("One or more questions failed to save. Please review the assessment.");
            }
          });
        },
        error: () => {
          this.loading = false;
          alert("Assessment could not be updated. Please try again.");
        }
      });
      return;
    }

    const validQuestions = this.getValidQuestions();

    if (!validQuestions.length) {
      alert("Please add at least one complete question with a correct answer.");
      this.loading = false;
      return;
    }

    this.assessmentService.createTopic({ name: this.topicName, description: this.topicDescription }).subscribe({
      next: (topic: any) => {
        let remaining = validQuestions.length;
        validQuestions.forEach(question => {
          this.assessmentService.createQuestion({
            topicId: topic.id,
            text: question.text,
            difficultyLevel: question.difficultyLevel,
            options: question.options
              .filter((option: any) => option.text?.trim())
              .map((option: any) => ({ text: option.text, isCorrect: option.isCorrect }))
          }).subscribe({
            next: () => {
              remaining--;
              if (remaining === 0) {
                this.recordAdminActivity('Assessment created', this.topicName, 'assessment');
                this.loading = false;
                alert("Assessment Created Successfully!");
                this.router.navigate(['/admin/assessments']);
              }
            },
            error: () => {
              this.loading = false;
              alert("A question failed to save. Please review the assessment.");
            }
          });
        });
      },
      error: () => {
        this.loading = false;
        alert("Assessment could not be created. Please try again.");
      }
    });
  }

  private getValidQuestions() {
    return this.questions.filter(question =>
      question.text?.trim() &&
      question.options.filter((option: any) => option.text?.trim()).length >= 2 &&
      question.options.some((option: any) => option.isCorrect)
    );
  }

  private recordAdminActivity(title: string, description: string, type: string) {
    const key = 'adminActivityLog';
    const current = JSON.parse(localStorage.getItem(key) || '[]');
    localStorage.setItem(key, JSON.stringify([
      { id: `${Date.now()}-${Math.random()}`, title, description, type, timestamp: new Date().toISOString() },
      ...current
    ].slice(0, 50)));
  }
}

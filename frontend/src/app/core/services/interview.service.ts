import { Injectable, inject, NgZone } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { Observable, map } from 'rxjs';

declare var webkitSpeechRecognition: any;

@Injectable({ providedIn: 'root' })
export class InterviewService {
  private http = inject(HttpClient);
  private zone = inject(NgZone);
  private recognition: any;
  private fullTranscript = '';

  constructor() {
    if (typeof window !== 'undefined' && 'webkitSpeechRecognition' in window) {
      this.recognition = new webkitSpeechRecognition();
      this.recognition.continuous = true;
      this.recognition.interimResults = true;
      this.recognition.lang = 'en-US';
    }
  }

  // ─── Backend Integration ───
  createSession(userId: string, topicName: string, questions: string[] = []): Observable<any> {
    return this.http.post(`${environment.apiBaseUrl}/interviews/sessions`, {
      userId,
      topicName,
      questions: questions.map((q, i) => ({ questionText: q, orderIndex: i }))
    });
  }

  generateCustomSession(userId: string, targetRole: string, resumeFile: File): Observable<any> {
    const formData = new FormData();
    formData.append('targetRole', targetRole);
    formData.append('resume', resumeFile);

    return this.http.post(`${environment.apiBaseUrl}/interviews/custom-session?userId=${userId}`, formData);
  }

  // ─── Web Speech API: Text-to-Speech ───
  speakText(text: string) {
    if (typeof window !== 'undefined' && 'speechSynthesis' in window) {
      window.speechSynthesis.cancel();
      const utterance = new SpeechSynthesisUtterance(text);
      utterance.pitch = 1.1;
      utterance.rate = 1.0;
      window.speechSynthesis.speak(utterance);
    }
  }

  // ─── Web Speech API: Speech-to-Text ───
  startListening(onResult: (text: string, isFinal: boolean) => void) {
    if (!this.recognition) return;

    this.fullTranscript = '';

    this.recognition.onresult = (event: any) => {
      let interimTranscript = '';
      let sessionFinal = '';

      for (let i = event.resultIndex; i < event.results.length; ++i) {
        const transcript = event.results[i][0].transcript;
        if (event.results[i].isFinal) {
          sessionFinal += transcript;
        } else {
          interimTranscript += transcript;
        }
      }

      if (sessionFinal) {
        this.fullTranscript += sessionFinal + ' ';
      }

      const displayText = (this.fullTranscript + interimTranscript).trim();

      // Use NgZone to ensure Angular picks up the change
      this.zone.run(() => {
        onResult(displayText, !!sessionFinal && !interimTranscript);
      });
    };

    this.recognition.onerror = (event: any) => {
      console.warn('Speech recognition error:', event.error);
      if (event.error !== 'no-speech') {
        this.zone.run(() => onResult(this.fullTranscript.trim(), true));
      }
    };

    this.recognition.onend = () => {
      // Restart if still supposed to be listening (continuous mode workaround)
    };

    try {
      this.recognition.start();
    } catch (e) {
      // Already started
    }
  }

  stopListening() {
    if (this.recognition) {
      try {
        this.recognition.stop();
      } catch (e) {
        // Not started
      }
    }
  }

  // ─── Gemini API: Evaluate answers ───
  evaluateAnswersWithGemini(qaPairs: { q: string; a: string }[]): Observable<any> {
    const prompt = `You are a strict but fair technical interviewer. Evaluate the following interview questions and candidate answers.

For each answer, assess:
- **Fluency**: How well-structured and natural the response is
- **Clarity**: How clearly the candidate communicated their ideas
- **Technical Knowledge**: Depth and accuracy of technical content
- **Confidence**: How assertively and convincingly they answered
- **Structure**: Logical flow and organization of the response

Questions and Answers:
${qaPairs.map((qa, i) => `Q${i + 1}: ${qa.q}\nA${i + 1}: ${qa.a}`).join('\n\n')}

Return ONLY valid JSON (no markdown code blocks) in this exact format:
{
  "overallRating": 7,
  "feedbackSummary": "Brief 2-sentence overall assessment",
  "detailedFeedback": [
    "Fluency: ...",
    "Clarity: ...",
    "Technical Knowledge: ...",
    "Confidence: ...",
    "Structure: ..."
  ]
}`;

    return this.http.post<any>(
      `https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent?key=${environment.geminiApiKey}`,
      { contents: [{ parts: [{ text: prompt }] }] }
    ).pipe(
      map(res => {
        const txt = res.candidates[0].content.parts[0].text;
        const cleaned = txt.replace(/```json/g, '').replace(/```/g, '').trim();
        return JSON.parse(cleaned);
      })
    );
  }
}

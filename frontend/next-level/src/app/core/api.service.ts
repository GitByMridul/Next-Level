import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import {
  ClaimTrialResult,
  CompleteResult,
  Completion,
  GoalOption,
  HistoryQuery,
  Ladder,
  OnboardingInput,
  Paged,
  PlayerSummary,
  Progress,
  ProgressRange,
  Quest,
  QuestInput,
  TodayResponse,
  TrialBoard,
  WeeklyInsight,
} from './models';

/**
 * One typed method per API endpoint. URLs are relative: in development the Angular dev server
 * proxies /api to the .NET API (proxy.conf.json); in production the API serves this app itself.
 */
@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  me(): Observable<PlayerSummary> {
    return this.http.get<PlayerSummary>('/api/me');
  }

  quests(includeInactive = false): Observable<Quest[]> {
    return this.http.get<Quest[]>('/api/quests', { params: { includeInactive } });
  }

  today(): Observable<TodayResponse> {
    return this.http.get<TodayResponse>('/api/quests/today');
  }

  createQuest(input: QuestInput): Observable<Quest> {
    return this.http.post<Quest>('/api/quests', input);
  }

  updateQuest(id: number, input: QuestInput): Observable<Quest> {
    return this.http.put<Quest>(`/api/quests/${id}`, input);
  }

  deactivateQuest(id: number): Observable<void> {
    return this.http.delete<void>(`/api/quests/${id}`);
  }

  reactivateQuest(id: number): Observable<Quest> {
    return this.http.post<Quest>(`/api/quests/${id}/reactivate`, {});
  }

  complete(id: number, body: { date?: string; amount?: number | null } = {}): Observable<CompleteResult> {
    return this.http.post<CompleteResult>(`/api/quests/${id}/complete`, body);
  }

  undo(id: number, date: string | null): Observable<void> {
    const params = date ? new HttpParams().set('date', date) : undefined;
    return this.http.delete<void>(`/api/quests/${id}/complete`, { params });
  }

  history(query: HistoryQuery): Observable<Paged<Completion>> {
    let params = new HttpParams().set('skip', query.skip).set('take', query.take).set('sort', query.sort);
    if (query.category) params = params.set('category', query.category);
    if (query.from) params = params.set('from', query.from);
    if (query.to) params = params.set('to', query.to);
    return this.http.get<Paged<Completion>>('/api/history', { params });
  }

  weeklyInsight(): Observable<WeeklyInsight> {
    return this.http.get<WeeklyInsight>('/api/insights/weekly');
  }

  progress(range: ProgressRange): Observable<Progress> {
    return this.http.get<Progress>('/api/insights/progress', { params: { range } });
  }

  ladder(): Observable<Ladder> {
    return this.http.get<Ladder>('/api/me/ladder');
  }

  acceptContract(days: number): Observable<void> {
    return this.http.post<void>('/api/me/contract', { days });
  }

  onboardingGoals(): Observable<{ goals: GoalOption[] }> {
    return this.http.get<{ goals: GoalOption[] }>('/api/onboarding');
  }

  completeOnboarding(input: OnboardingInput): Observable<void> {
    return this.http.post<void>('/api/onboarding', input);
  }

  trials(): Observable<TrialBoard> {
    return this.http.get<TrialBoard>('/api/trials');
  }

  startTrial(key: string): Observable<void> {
    return this.http.post<void>(`/api/trials/${encodeURIComponent(key)}/start`, {});
  }

  claimTrial(id: number): Observable<ClaimTrialResult> {
    return this.http.post<ClaimTrialResult>(`/api/trials/active/${id}/claim`, {});
  }

  dropTrial(id: number): Observable<void> {
    return this.http.delete<void>(`/api/trials/active/${id}`);
  }
}

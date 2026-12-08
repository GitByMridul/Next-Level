// TypeScript mirrors of the API's DTOs (C# PascalCase properties arrive as camelCase JSON).

export type QuestCategory = 'Body' | 'Mind' | 'Career' | 'Discipline';
export type QuestFrequency = 'Daily' | 'Weekly' | 'OneOff';
export type HistorySort = 'DateDesc' | 'DateAsc' | 'XpDesc' | 'XpAsc';

export const CATEGORIES: readonly QuestCategory[] = ['Body', 'Mind', 'Career', 'Discipline'];
export const FREQUENCIES: readonly QuestFrequency[] = ['Daily', 'Weekly', 'OneOff'];

export const STAT_NAMES: Record<QuestCategory, string> = {
  Body: 'Vitality',
  Mind: 'Intellect',
  Career: 'Drive',
  Discipline: 'Discipline',
};

export const FREQUENCY_LABELS: Record<QuestFrequency, string> = {
  Daily: 'Daily',
  Weekly: 'Weekly',
  OneOff: 'One-off',
};

export interface AuthResponse {
  token: string;
  expiresAtUtc: string;
  displayName: string;
}

export interface Quest {
  id: number;
  title: string;
  category: QuestCategory;
  xpReward: number;
  frequency: QuestFrequency;
  dailyTarget: number | null;
  isActive: boolean;
}

export interface QuestInput {
  title: string;
  category: QuestCategory;
  xpReward: number;
  frequency: QuestFrequency;
  dailyTarget: number | null;
}

export interface TodayQuest {
  quest: Quest;
  isDone: boolean;
  completedOn: string | null;
  amount: number | null;
}

export interface TodayResponse {
  today: string;
  quests: TodayQuest[];
}

export interface Completion {
  id: number;
  questId: number;
  questTitle: string;
  category: QuestCategory;
  localDate: string;
  amount: number | null;
  xpAwarded: number;
  completedAtUtc: string;
}

export interface CompleteResult {
  completion: Completion;
  alreadyCompleted: boolean;
  xpGained: number;
  totalXp: number;
  level: number;
  leveledUp: boolean;
}

export interface Stat {
  category: QuestCategory;
  name: string;
  xp: number;
  level: number;
}

export interface Streak {
  current: number;
  longest: number;
  completedToday: boolean;
  penaltyActive: boolean;
}

export interface PlayerSummary {
  displayName: string;
  email: string;
  timeZoneId: string;
  today: string;
  totalXp: number;
  level: number;
  xpIntoLevel: number;
  xpForNextLevel: number;
  stats: Stat[];
  streak: Streak;
}

export interface HistoryQuery {
  skip: number;
  take: number;
  sort: HistorySort;
  category: QuestCategory | null;
  from: string | null;
  to: string | null;
}

export interface Paged<T> {
  items: T[];
  totalCount: number;
  skip: number;
  take: number;
}

export interface QuestSuggestion {
  title: string;
  category: QuestCategory;
  frequency: QuestFrequency;
  xpReward: number;
  dailyTarget: number | null;
  reason: string;
}

export interface WeeklyInsight {
  weekStart: string;
  weekEnd: string;
  totalXp: number;
  completionCount: number;
  activeDays: number;
  xpByCategory: { category: QuestCategory; statName: string; xp: number }[];
  summary: string;
  suggestions: QuestSuggestion[];
}

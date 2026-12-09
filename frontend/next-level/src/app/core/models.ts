// TypeScript mirrors of the API's DTOs (C# PascalCase properties arrive as camelCase JSON).

export type QuestCategory = 'Body' | 'Mind' | 'Career' | 'Discipline';
export type QuestFrequency = 'Daily' | 'Weekly' | 'OneOff';
export type HistorySort = 'DateDesc' | 'DateAsc' | 'XpDesc' | 'XpAsc';
export type PlayerRank = 'E' | 'D' | 'C' | 'B' | 'A' | 'S';
export type TrialGoal = 'Completions' | 'ActiveDays';
export type TrialStatus = 'InProgress' | 'ReadyToClaim' | 'Failed' | 'Cleared';

export const RANKS: readonly PlayerRank[] = ['E', 'D', 'C', 'B', 'A', 'S'];

/** Level each rank opens at. Mirrors backend Game/Ranks.cs (the server stays the source of truth for the player's rank). */
export const RANK_MIN_LEVELS: readonly number[] = [1, 5, 10, 20, 30, 45];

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
  /** False until the welcome questionnaire is answered or skipped. */
  onboarded: boolean;
}

export type Pace = 'Gentle' | 'Steady' | 'Push';

export interface GoalStep {
  title: string;
  target: number | null;
}

/** One goal the welcome questionnaire offers, in three difficulties. The catalog lives on the server. */
export interface GoalOption {
  key: string;
  category: QuestCategory;
  xpReward: number;
  gentle: GoalStep;
  steady: GoalStep;
  push: GoalStep;
}

export interface OnboardingInput {
  goals: string[];
  pace: Pace;
  mainGoal: string | null;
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

export interface DailyClear {
  dailyTotal: number;
  dailyDone: number;
  cleared: boolean;
  /** Paid (if cleared) or on offer (if not yet). */
  bonus: number;
}

export interface TodayResponse {
  today: string;
  quests: TodayQuest[];
  dailyClear: DailyClear;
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
  /** Quest XP plus any Daily Clear bonus. */
  xpGained: number;
  dailyClearBonus: number;
  totalXp: number;
  level: number;
  leveledUp: boolean;
  rank: PlayerRank;
  rankedUp: boolean;
}

export interface Stat {
  category: QuestCategory;
  name: string;
  xp: number;
  level: number;
}

export interface RankInfo {
  current: PlayerRank;
  next: PlayerRank | null;
  nextRankLevel: number | null;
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
  rank: RankInfo;
  stats: Stat[];
  streak: Streak;
  mainGoal: string | null;
  /** Null until the player signs the contract after the rule book. */
  contract: Contract | null;
}

export interface Contract {
  days: number;
  startDate: string;
  endDate: string;
  dayNumber: number;
  completed: boolean;
}

export interface LadderEntry {
  position: number;
  name: string;
  title: string;
  rating: number;
  isYou: boolean;
}

export interface LadderDivision {
  name: string;
  minRating: number;
  entries: LadderEntry[];
}

/** Power (can go down) and the player's place among the rivals. */
export interface Ladder {
  rating: number;
  position: number;
  total: number;
  division: string;
  lastDayChange: number;
  missedInARow: number;
  nextMissPenalty: number;
  divisions: LadderDivision[];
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

export interface ActiveTrial {
  id: number;
  key: string;
  title: string;
  description: string;
  rank: PlayerRank;
  category: QuestCategory | null;
  goal: TrialGoal;
  target: number;
  progress: number;
  startDate: string;
  endDate: string;
  daysLeft: number;
  status: TrialStatus;
  xpReward: number;
}

export interface TrialCard {
  key: string;
  title: string;
  description: string;
  rank: PlayerRank;
  category: QuestCategory | null;
  goal: TrialGoal;
  target: number;
  durationDays: number;
  xpReward: number;
  locked: boolean;
  inProgress: boolean;
  timesCleared: number;
}

export interface TrialBoard {
  rank: PlayerRank;
  maxActive: number;
  active: ActiveTrial[];
  library: TrialCard[];
}

export interface ClaimTrialResult {
  xpGained: number;
  totalXp: number;
  level: number;
  leveledUp: boolean;
  rank: PlayerRank;
  rankedUp: boolean;
}

export type ProgressRange = 'Week' | 'Month' | 'Overall';

export interface Progress {
  range: ProgressRange;
  totalXp: number;
  totalCompletions: number;
  /** Week/Month: one per day. Overall: one per month (start = first of the month). */
  buckets: { start: string; xp: number; completions: number }[];
}

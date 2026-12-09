import { QuestInput } from '../../core/models';

export interface SideQuest extends QuestInput {
  /** One line on why it helps with focus and follow-through. */
  why: string;
}

const side = (title: string, category: QuestInput['category'], xpReward: number, why: string): SideQuest =>
  ({ title, category, xpReward, frequency: 'OneOff', dailyTarget: null, why });

/**
 * Small, quick wins that help an ADHD brain get started: short, concrete, a clear finish line.
 * Taking one adds it as a one-off quest, so it shows under Side tasks with the focus timer.
 */
export const SIDE_QUESTS: readonly SideQuest[] = [
  side('Brain dump: 5 min of every open loop on paper', 'Mind', 15, 'Out of your head, off your working memory.'),
  side('Do the task you are avoiding for 5 minutes', 'Discipline', 20, 'Starting is the hard part; 5 minutes is allowed to be bad.'),
  side('2-minute tidy: clear one surface', 'Discipline', 10, 'A tiny visible win gets momentum going.'),
  side('Pick tomorrow’s top 3 tasks', 'Career', 15, 'Deciding tonight saves tomorrow’s willpower.'),
  side('Phone in another room for 25 minutes', 'Discipline', 15, 'Out of sight beats out of willpower.'),
  side('Body double: work 15 min alongside someone', 'Career', 15, 'Another person nearby makes it easier to stay on task.'),
  side('10-minute walk outside, no phone', 'Body', 15, 'Movement resets restless attention.'),
  side('Drink a full glass of water', 'Body', 5, 'An easy yes to break a stuck moment.'),
  side('Stretch for 5 minutes', 'Body', 10, 'Gives fidgety energy somewhere to go.'),
  side('Reply to one message you have put off', 'Career', 10, 'Closes a loop that keeps nagging.'),
  side('Make a launch pad: keys, wallet, phone in one spot', 'Discipline', 10, 'A fixed home means less searching and fewer late starts.'),
  side('Box breathing: 4 slow rounds', 'Mind', 10, 'Calms an overloaded mind before the next task.'),
  side('Set a timer and single-task for 15 minutes', 'Mind', 15, 'One thing, one timer, one finish line.'),
  // Research-backed (adult ADHD meta-analyses; small trials, so "promising", not proven):
  side('10-minute guided mindfulness meditation', 'Mind', 20, 'Studies show modest gains in attention and mood; best done daily.'),
  side('20 minutes of cardio: run, cycle or brisk walk', 'Body', 25, 'Aerobic exercise improves impulse control, even after one session.'),
  side('Break one big task into its first 3 tiny steps', 'Career', 15, 'A core CBT skill for ADHD: make the next step obvious.'),
  // General habit advice; not tested in ADHD trials found so far:
  side('Write an if-then plan: “If it is 9 pm, then I…”', 'Discipline', 10, 'If-then plans turn intentions into automatic cues.'),
  side('Screens off 30 minutes before bed', 'Discipline', 15, 'Poor sleep makes focus and impulsivity worse the next day.'),
];

/** Side quests worth offering: not already on today’s list (any case), and not the one showing now. */
export function sideQuestCandidates(pool: readonly SideQuest[], takenTitles: readonly string[], current?: SideQuest | null): SideQuest[] {
  const taken = new Set(takenTitles.map((t) => t.toLowerCase()));
  return pool.filter((q) => !taken.has(q.title.toLowerCase()) && q !== current);
}

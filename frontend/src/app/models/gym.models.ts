export interface AuthUser {
  id: number;
  email: string;
  name: string;
  role: string;
  memberId?: number;
  memberCode?: string;
}

export interface Plan {
  id: number;
  name: string;
  duration_days: number;
  price: number;
  description: string;
  is_active: number;
}

export type ComputedStatus = 'active' | 'expiring_soon' | 'expired' | 'paused' | 'inactive';

export interface Member {
  id: number;
  member_code: string;
  full_name: string;
  phone: string;
  email: string;
  gender: string;
  goal: string;
  plan_id: number | null;
  plan_name: string | null;
  plan_duration_days: number | null;
  plan_price: number | null;
  subscription_start: string;
  subscription_end: string;
  status: string;
  whatsapp_opt_in: number;
  notes: string;
  days_remaining: number;
  computed_status: ComputedStatus;
  checked_in_today: boolean;
  current_streak: number;
}

export interface RenewalCandidate extends Member {
  preview_message: string;
  already_sent_today: boolean;
}

export interface AttendanceRecord {
  id: number;
  member_id: number;
  attendance_date: string;
  check_in_time: string;
  check_out_time: string | null;
  source: string;
  greeting_shown: string;
  full_name?: string;
  member_code?: string;
  phone?: string;
  subscription_end?: string;
  plan_name?: string;
}

export interface CheckInResponse {
  alreadyCheckedIn: boolean;
  member: Member;
  attendance: AttendanceRecord;
  greeting: {
    title: string;
    category: string;
    message: string;
  };
  subscriptionWarning: string | null;
}

export interface MotivationTemplate {
  id: number;
  title: string;
  category: 'morning' | 'strength' | 'consistency' | 'recovery' | 'milestone';
  message_template: string;
  is_active: number;
}

export interface Announcement {
  id: number;
  title: string;
  message: string;
  audience: 'all' | 'active' | 'expiring_soon' | 'expired';
  channel: 'whatsapp' | 'in_app' | 'both';
  status: 'draft' | 'scheduled' | 'sending' | 'sent' | 'failed';
  scheduled_at: string | null;
  sent_at: string | null;
  total_recipients: number;
  sent_count: number;
  failed_count: number;
  created_at: string;
}

export interface WhatsAppLog {
  id: number;
  member_id: number | null;
  recipient_name: string;
  recipient_phone: string;
  message_type: 'daily_greeting' | 'renewal_alert' | 'announcement' | 'manual' | 'welcome';
  message_body: string;
  provider: string;
  status: string;
  external_message_id: string;
  error_message: string;
  created_at: string;
}

export interface GymSettings {
  gym_name: string;
  currency_symbol: string;
  daily_greeting_enabled: boolean;
  daily_greeting_time: string;
  renewal_alert_enabled: boolean;
  renewal_alert_days_before: number;
  renewal_alert_time: string;
  announcement_scheduler_enabled: boolean;
  whatsapp_provider: 'simulator' | 'meta_cloud' | 'twilio';
  whatsapp_phone_number_id: string;
  whatsapp_access_token: string;
  twilio_account_sid: string;
  twilio_auth_token: string;
  twilio_whatsapp_from: string;
  google_client_id: string;
  google_client_secret: string;
  github_client_id: string;
  github_client_secret: string;
}

export interface OAuthProvidersStatus {
  google: { configured: boolean };
  github: { configured: boolean };
}

export interface DashboardData {
  date: string;
  settings: {
    gym_name: string;
    currency_symbol: string;
    renewal_alert_days_before: number;
    whatsapp_provider: string;
  };
  kpis: {
    totalMembers: number;
    activeMembers: number;
    expiringSoonCount: number;
    expiredCount: number;
    todayCheckins: number;
    attendanceRate: number;
    whatsappSentToday: number;
    monthlyRevenue: number;
  };
  expiringSoonMembers: RenewalCandidate[];
  todayAttendance: AttendanceRecord[];
  upcomingAnnouncements: Announcement[];
  dailyMotivationSpotlight: {
    title: string;
    category: string;
    message: string;
  };
  attendanceTrend: Array<{ date: string; count: number }>;
}

export interface MemberAttendanceRecord {
  id: number;
  attendance_date: string;
  check_in_time: string;
  check_out_time: string | null;
  source: string;
  greeting_shown: string;
  duration_minutes: number | null;
}

export interface MemberOverview {
  today: string;
  gymName: string;
  currencySymbol: string;
  member: Member;
  todayAttendance: MemberAttendanceRecord | null;
  weeklyGoal: {
    weekStart: string;
    weekEnd: string;
    targetWorkouts: number;
    completedWorkouts: number;
    goalNote: string;
    currentWeightKg: number | null;
    targetWeightKg: number | null;
  };
  dailyMotivation: {
    title: string;
    category: string;
    message: string;
  };
  planProgress: {
    workoutDone: number;
    workoutTotal: number;
    mealsDone: number;
    mealsTotal: number;
  };
  announcements: Array<{
    id: number;
    title: string;
    message: string;
    audience: string;
    sent_at: string | null;
    created_at: string;
  }>;
  payments: Array<{
    id: number;
    amount: number;
    payment_method: string;
    period_start: string;
    period_end: string;
    paid_at: string;
    plan_name: string | null;
  }>;
}

export interface MemberAttendanceStats {
  summary: {
    currentStreak: number;
    thisWeekCount: number;
    thisMonthCount: number;
    totalSessions: number;
    totalWorkoutMinutes: number;
    avgWorkoutMinutes: number;
  };
  records: MemberAttendanceRecord[];
}

export interface WorkoutPlanItem {
  id: number;
  day_label: string;
  focus_title: string;
  exercise_name: string;
  sets_reps: string;
  rest_seconds: number;
  notes: string;
  completed_today: boolean;
}

export interface MealPlanItem {
  id: number;
  meal_slot: string;
  title: string;
  items_description: string;
  calories: number;
  protein_g: number;
  carbs_g: number;
  fats_g: number;
  completed_today: boolean;
}

export interface MemberPlansData {
  date: string;
  focusTitle: string;
  workoutItems: WorkoutPlanItem[];
  mealItems: MealPlanItem[];
  macroTotals: {
    calories: number;
    protein_g: number;
    carbs_g: number;
    fats_g: number;
  };
}

export interface CommunityMessage {
  id: number;
  member_id: number | null;
  author_name: string;
  author_role: string;
  author_badge: string;
  category: 'motivation' | 'pr' | 'question' | 'general';
  message: string;
  likes_count: number;
  liked_by_me: boolean;
  created_at: string;
}

export interface MemberQuery {
  id: number;
  member_id: number;
  subject: string;
  category: 'training' | 'diet' | 'membership' | 'facility' | 'other';
  message: string;
  status: 'open' | 'replied' | 'resolved';
  admin_reply: string;
  replied_at: string | null;
  created_at: string;
  full_name?: string;
  member_code?: string;
  phone?: string;
}

export interface ProgressLog {
  id: number;
  member_id: number;
  log_date: string;
  weight_kg: number | null;
  water_liters: number | null;
  notes: string;
  created_at: string;
}

export interface WorkoutLog {
  id: number;
  member_id: number;
  log_date: string;
  exercise_name: string;
  category: string;
  sets_reps: string;
  weight_kg: number | null;
  duration_minutes: number | null;
  calories_burned: number | null;
  notes: string;
  created_at: string;
}

export interface DietLog {
  id: number;
  member_id: number;
  log_date: string;
  meal_slot: string;
  food_name: string;
  calories: number;
  protein_g: number;
  carbs_g: number;
  fats_g: number;
  notes: string;
  created_at: string;
}

export interface MemberWorkoutHistoryDay {
  date: string;
  attendance: {
    id: number;
    check_in_time: string;
    check_out_time: string | null;
    source: string;
    duration_minutes: number | null;
  } | null;
  completedPlanItems: Array<{
    id: number;
    item_id: number;
    exercise_name: string;
    focus_title: string;
    sets_reps: string;
    rest_seconds: number;
    completed_at: string;
  }>;
  customLogs: WorkoutLog[];
  totalExercises: number;
  totalDurationMinutes: number;
  totalCaloriesBurned: number;
}

export interface MemberWorkoutHistory {
  summary: {
    fromDate: string;
    toDate: string;
    days: number;
    currentStreak: number;
    totalDaysTrained: number;
    totalExercisesCompleted: number;
    planCompletionsCount: number;
    customLogsCount: number;
    totalGymMinutes: number;
    totalCustomMinutes: number;
    totalCaloriesBurned: number;
  };
  daysHistory: MemberWorkoutHistoryDay[];
}

export interface MemberDietHistoryDay {
  date: string;
  totalCalories: number;
  totalProteinG: number;
  totalCarbsG: number;
  totalFatsG: number;
  targetCalories: number;
  targetProteinG: number;
  targetCarbsG: number;
  targetFatsG: number;
  waterLiters: number | null;
  completedPlanMeals: Array<{
    id: number;
    item_id: number;
    meal_slot: string;
    title: string;
    items_description: string;
    calories: number;
    protein_g: number;
    carbs_g: number;
    fats_g: number;
    completed_at: string;
  }>;
  customLogs: DietLog[];
  totalMealsCount: number;
}

export interface MemberDietHistory {
  summary: {
    fromDate: string;
    toDate: string;
    days: number;
    totalDaysLogged: number;
    totalMealsLogged: number;
    planMealsCount: number;
    customLogsCount: number;
    avgDailyCalories: number;
    avgDailyProteinG: number;
    avgDailyCarbsG: number;
    avgDailyFatsG: number;
    targetDailyCalories: number;
    targetDailyProteinG: number;
    avgWaterLiters: number | null;
  };
  daysHistory: MemberDietHistoryDay[];
}

export interface AdminUserHistorySummary {
  member_id: number;
  member_code: string;
  full_name: string;
  goal: string;
  computed_status: ComputedStatus;
  current_streak: number;
  checkins_count: number;
  workouts_completed: number;
  meals_logged: number;
  total_calories: number;
  avg_daily_calories: number;
  avg_daily_protein_g: number;
  last_active_date: string | null;
}

export interface AdminActivityFeedItem {
  id: string;
  member_id: number;
  member_code: string;
  full_name: string;
  activity_type: 'workout' | 'diet' | 'attendance';
  source_kind: string;
  date: string;
  title: string;
  subtitle: string;
  calories: number | null;
  protein_g: number | null;
  carbs_g: number | null;
  fats_g: number | null;
  duration_minutes: number | null;
  timestamp: string;
}

export interface AdminAllUsersHistory {
  summary: {
    fromDate: string;
    toDate: string;
    days: number;
    totalMembersTracked: number;
    totalWorkoutsLogged: number;
    totalMealsLogged: number;
    totalCheckIns: number;
  };
  memberSummaries: AdminUserHistorySummary[];
  activityFeed: AdminActivityFeedItem[];
}

export interface AdminMemberFullHistory {
  member: Member;
  workoutHistory: MemberWorkoutHistory;
  dietHistory: MemberDietHistory;
  progressLogs: ProgressLog[];
}

--
-- PostgreSQL database dump
--

\restrict dObUFzt1cbWxrczJX2NVkY386rRUm6RPRfuY9MjJX5lk80lZ0evkPc4csjAI14B

-- Dumped from database version 16.3
-- Dumped by pg_dump version 17.7

SET statement_timeout = 0;
SET lock_timeout = 0;
SET idle_in_transaction_session_timeout = 0;
SET transaction_timeout = 0;
SET client_encoding = 'UTF8';
SET standard_conforming_strings = on;
SELECT pg_catalog.set_config('search_path', '', false);
SET check_function_bodies = false;
SET xmloption = content;
SET client_min_messages = warning;
SET row_security = off;

ALTER TABLE IF EXISTS ONLY public.payments DROP CONSTRAINT IF EXISTS "FK_payments_plans_plan_id";
ALTER TABLE IF EXISTS ONLY public.payments DROP CONSTRAINT IF EXISTS "FK_payments_members_member_id";
ALTER TABLE IF EXISTS ONLY public.members DROP CONSTRAINT IF EXISTS "FK_members_plans_plan_id";
ALTER TABLE IF EXISTS ONLY public.member_queries DROP CONSTRAINT IF EXISTS "FK_member_queries_members_member_id";
ALTER TABLE IF EXISTS ONLY public.attendance DROP CONSTRAINT IF EXISTS "FK_attendance_members_member_id";
DROP INDEX IF EXISTS public.idx_whatsapp_logs_created;
DROP INDEX IF EXISTS public.idx_members_sub_end;
DROP INDEX IF EXISTS public.idx_attendance_date;
DROP INDEX IF EXISTS public.idx_announcements_status_sched;
DROP INDEX IF EXISTS public."IX_workout_completions_member_id_item_id_completed_date";
DROP INDEX IF EXISTS public."IX_whatsapp_logs_dedupe_key";
DROP INDEX IF EXISTS public."IX_users_email";
DROP INDEX IF EXISTS public."IX_plans_name";
DROP INDEX IF EXISTS public."IX_payments_plan_id";
DROP INDEX IF EXISTS public."IX_payments_member_id";
DROP INDEX IF EXISTS public."IX_members_subscription_end";
DROP INDEX IF EXISTS public."IX_members_plan_id";
DROP INDEX IF EXISTS public."IX_members_member_code";
DROP INDEX IF EXISTS public."IX_member_queries_member_id";
DROP INDEX IF EXISTS public."IX_meal_completions_member_id_item_id_completed_date";
DROP INDEX IF EXISTS public."IX_attendance_member_id_attendance_date";
DROP INDEX IF EXISTS public."IX_attendance_attendance_date";
ALTER TABLE IF EXISTS ONLY public.workout_plan_items DROP CONSTRAINT IF EXISTS "PK_workout_plan_items";
ALTER TABLE IF EXISTS ONLY public.workout_completions DROP CONSTRAINT IF EXISTS "PK_workout_completions";
ALTER TABLE IF EXISTS ONLY public.whatsapp_logs DROP CONSTRAINT IF EXISTS "PK_whatsapp_logs";
ALTER TABLE IF EXISTS ONLY public.users DROP CONSTRAINT IF EXISTS "PK_users";
ALTER TABLE IF EXISTS ONLY public.settings DROP CONSTRAINT IF EXISTS "PK_settings";
ALTER TABLE IF EXISTS ONLY public.plans DROP CONSTRAINT IF EXISTS "PK_plans";
ALTER TABLE IF EXISTS ONLY public.payments DROP CONSTRAINT IF EXISTS "PK_payments";
ALTER TABLE IF EXISTS ONLY public.motivation_templates DROP CONSTRAINT IF EXISTS "PK_motivation_templates";
ALTER TABLE IF EXISTS ONLY public.members DROP CONSTRAINT IF EXISTS "PK_members";
ALTER TABLE IF EXISTS ONLY public.member_queries DROP CONSTRAINT IF EXISTS "PK_member_queries";
ALTER TABLE IF EXISTS ONLY public.member_progress_logs DROP CONSTRAINT IF EXISTS "PK_member_progress_logs";
ALTER TABLE IF EXISTS ONLY public.meal_plan_items DROP CONSTRAINT IF EXISTS "PK_meal_plan_items";
ALTER TABLE IF EXISTS ONLY public.meal_completions DROP CONSTRAINT IF EXISTS "PK_meal_completions";
ALTER TABLE IF EXISTS ONLY public.community_messages DROP CONSTRAINT IF EXISTS "PK_community_messages";
ALTER TABLE IF EXISTS ONLY public.community_likes DROP CONSTRAINT IF EXISTS "PK_community_likes";
ALTER TABLE IF EXISTS ONLY public.attendance DROP CONSTRAINT IF EXISTS "PK_attendance";
ALTER TABLE IF EXISTS ONLY public.announcements DROP CONSTRAINT IF EXISTS "PK_announcements";
DROP TABLE IF EXISTS public.workout_plan_items;
DROP TABLE IF EXISTS public.workout_completions;
DROP TABLE IF EXISTS public.whatsapp_logs;
DROP TABLE IF EXISTS public.users;
DROP TABLE IF EXISTS public.settings;
DROP TABLE IF EXISTS public.plans;
DROP TABLE IF EXISTS public.payments;
DROP TABLE IF EXISTS public.motivation_templates;
DROP TABLE IF EXISTS public.members;
DROP TABLE IF EXISTS public.member_queries;
DROP TABLE IF EXISTS public.member_progress_logs;
DROP TABLE IF EXISTS public.meal_plan_items;
DROP TABLE IF EXISTS public.meal_completions;
DROP TABLE IF EXISTS public.community_messages;
DROP TABLE IF EXISTS public.community_likes;
DROP TABLE IF EXISTS public.attendance;
DROP TABLE IF EXISTS public.announcements;
SET default_tablespace = '';

SET default_table_access_method = heap;

--
-- Name: announcements; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.announcements (
    id integer NOT NULL,
    title text NOT NULL,
    message text NOT NULL,
    audience text NOT NULL,
    channel text NOT NULL,
    status text NOT NULL,
    scheduled_at text,
    sent_at text,
    total_recipients integer NOT NULL,
    sent_count integer NOT NULL,
    failed_count integer NOT NULL,
    created_at text NOT NULL
);


--
-- Name: announcements_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public.announcements ALTER COLUMN id ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public.announcements_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: attendance; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.attendance (
    id integer NOT NULL,
    member_id integer NOT NULL,
    attendance_date text NOT NULL,
    check_in_time text NOT NULL,
    check_out_time text,
    source text NOT NULL,
    greeting_shown text NOT NULL,
    created_at text NOT NULL
);


--
-- Name: attendance_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public.attendance ALTER COLUMN id ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public.attendance_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: community_likes; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.community_likes (
    message_id integer NOT NULL,
    member_id integer NOT NULL
);


--
-- Name: community_messages; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.community_messages (
    id integer NOT NULL,
    member_id integer,
    author_name text NOT NULL,
    author_role text NOT NULL,
    author_badge text NOT NULL,
    category text NOT NULL,
    message text NOT NULL,
    created_at text NOT NULL
);


--
-- Name: community_messages_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public.community_messages ALTER COLUMN id ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public.community_messages_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: meal_completions; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.meal_completions (
    id integer NOT NULL,
    member_id integer NOT NULL,
    item_id integer NOT NULL,
    completed_date text NOT NULL,
    created_at text NOT NULL
);


--
-- Name: meal_completions_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public.meal_completions ALTER COLUMN id ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public.meal_completions_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: meal_plan_items; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.meal_plan_items (
    id integer NOT NULL,
    member_id integer,
    meal_slot text NOT NULL,
    title text NOT NULL,
    items_description text NOT NULL,
    calories integer NOT NULL,
    protein_g integer NOT NULL,
    carbs_g integer NOT NULL,
    fats_g integer NOT NULL,
    sort_order integer NOT NULL
);


--
-- Name: meal_plan_items_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public.meal_plan_items ALTER COLUMN id ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public.meal_plan_items_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: member_progress_logs; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.member_progress_logs (
    id integer NOT NULL,
    member_id integer NOT NULL,
    log_date text NOT NULL,
    weight_kg double precision,
    water_liters double precision,
    notes text NOT NULL,
    created_at text NOT NULL
);


--
-- Name: member_progress_logs_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public.member_progress_logs ALTER COLUMN id ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public.member_progress_logs_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: member_queries; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.member_queries (
    id integer NOT NULL,
    member_id integer NOT NULL,
    subject text NOT NULL,
    category text NOT NULL,
    message text NOT NULL,
    status text NOT NULL,
    admin_reply text NOT NULL,
    replied_at text,
    created_at text NOT NULL
);


--
-- Name: member_queries_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public.member_queries ALTER COLUMN id ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public.member_queries_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: members; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.members (
    id integer NOT NULL,
    member_code text NOT NULL,
    full_name text NOT NULL,
    phone text NOT NULL,
    email text NOT NULL,
    gender text NOT NULL,
    goal text NOT NULL,
    plan_id integer,
    subscription_start text NOT NULL,
    subscription_end text NOT NULL,
    status text NOT NULL,
    whatsapp_opt_in integer NOT NULL,
    notes text NOT NULL,
    pin_hash text NOT NULL,
    weekly_workout_target integer NOT NULL,
    weekly_goal_note text NOT NULL,
    current_weight_kg double precision,
    target_weight_kg double precision,
    oauth_provider text NOT NULL,
    oauth_subject text NOT NULL,
    created_at text NOT NULL,
    updated_at text NOT NULL
);


--
-- Name: members_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public.members ALTER COLUMN id ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public.members_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: motivation_templates; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.motivation_templates (
    id integer NOT NULL,
    title text NOT NULL,
    category text NOT NULL,
    message_template text NOT NULL,
    is_active integer NOT NULL,
    created_at text NOT NULL
);


--
-- Name: motivation_templates_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public.motivation_templates ALTER COLUMN id ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public.motivation_templates_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: payments; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.payments (
    id integer NOT NULL,
    member_id integer NOT NULL,
    plan_id integer,
    amount double precision NOT NULL,
    payment_method text NOT NULL,
    period_start text NOT NULL,
    period_end text NOT NULL,
    paid_at text NOT NULL,
    notes text NOT NULL
);


--
-- Name: payments_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public.payments ALTER COLUMN id ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public.payments_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: plans; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.plans (
    id integer NOT NULL,
    name text NOT NULL,
    duration_days integer NOT NULL,
    price double precision NOT NULL,
    description text NOT NULL,
    is_active integer NOT NULL,
    created_at text NOT NULL
);


--
-- Name: plans_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public.plans ALTER COLUMN id ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public.plans_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: settings; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.settings (
    key text NOT NULL,
    value text NOT NULL,
    updated_at text NOT NULL
);


--
-- Name: users; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.users (
    id integer NOT NULL,
    name text NOT NULL,
    email text NOT NULL,
    password_hash text NOT NULL,
    role text NOT NULL,
    oauth_provider text NOT NULL,
    oauth_subject text NOT NULL,
    created_at text NOT NULL
);


--
-- Name: users_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public.users ALTER COLUMN id ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public.users_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: whatsapp_logs; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.whatsapp_logs (
    id integer NOT NULL,
    member_id integer,
    recipient_name text NOT NULL,
    recipient_phone text NOT NULL,
    message_type text NOT NULL,
    message_body text NOT NULL,
    provider text NOT NULL,
    status text NOT NULL,
    external_message_id text NOT NULL,
    error_message text NOT NULL,
    dedupe_key text,
    announcement_id integer,
    created_at text NOT NULL
);


--
-- Name: whatsapp_logs_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public.whatsapp_logs ALTER COLUMN id ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public.whatsapp_logs_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: workout_completions; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.workout_completions (
    id integer NOT NULL,
    member_id integer NOT NULL,
    item_id integer NOT NULL,
    completed_date text NOT NULL,
    created_at text NOT NULL
);


--
-- Name: workout_completions_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public.workout_completions ALTER COLUMN id ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public.workout_completions_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Name: workout_plan_items; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.workout_plan_items (
    id integer NOT NULL,
    member_id integer,
    day_label text NOT NULL,
    focus_title text NOT NULL,
    exercise_name text NOT NULL,
    sets_reps text NOT NULL,
    rest_seconds integer NOT NULL,
    notes text NOT NULL,
    sort_order integer NOT NULL
);


--
-- Name: workout_plan_items_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

ALTER TABLE public.workout_plan_items ALTER COLUMN id ADD GENERATED BY DEFAULT AS IDENTITY (
    SEQUENCE NAME public.workout_plan_items_id_seq
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1
);


--
-- Data for Name: announcements; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public.announcements (id, title, message, audience, channel, status, scheduled_at, sent_at, total_recipients, sent_count, failed_count, created_at) FROM stdin;
1	Sunday Mobility & Recovery Workshop	Team IronPulse! Join Coach Vikram this Sunday at 8:00 AM for a free 45-min Mobility & Injury Prevention session. Bring a towel & water!	active	whatsapp	sent	\N	2026-12-09T07:02:32	6	6	0	2026-12-09T07:02:32
2	New Year Transformation Challenge	Registrations open for our 8-Week Strength & Fat-Loss Challenge! Early-bird 15% off for renewing members this week.	all	whatsapp	scheduled	2026-12-10T08:00	\N	0	0	0	2026-12-09T07:02:32
\.


--
-- Data for Name: attendance; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public.attendance (id, member_id, attendance_date, check_in_time, check_out_time, source, greeting_shown, created_at) FROM stdin;
1	1	2026-12-06	2026-12-06T06:35:00	\N	mobile	Morning Ignition! Streak alive!	2026-12-09T07:02:32
2	1	2026-12-07	2026-12-07T06:35:00	\N	mobile	Morning Ignition! Streak alive!	2026-12-09T07:02:32
3	1	2026-12-08	2026-12-08T06:35:00	\N	mobile	Morning Ignition! Streak alive!	2026-12-09T07:02:32
4	1	2026-12-09	2026-12-09T06:35:00	\N	mobile	Morning Ignition! Streak alive!	2026-12-09T07:02:32
5	2	2026-12-07	2026-12-07T07:15:00	\N	kiosk	Consistency beats intensity!	2026-12-09T07:02:32
6	2	2026-12-08	2026-12-08T07:15:00	\N	kiosk	Consistency beats intensity!	2026-12-09T07:02:32
7	5	2026-12-09	2026-12-09T07:05:00	\N	qr	Rise and grind, Kabir!	2026-12-09T07:02:32
\.


--
-- Data for Name: community_likes; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public.community_likes (message_id, member_id) FROM stdin;
\.


--
-- Data for Name: community_messages; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public.community_messages (id, member_id, author_name, author_role, author_badge, category, message, created_at) FROM stdin;
1	\N	Coach Vikram	admin	Head Coach	motivation	Welcome to the IronPulse Community Board! Share your workout wins, daily streaks, and encouragement with the crew.	2026-12-09T07:02:32
2	1	Aarav Sharma	member	4d Streak	pr	Hit a new personal best on squats today! Morning batch energy was unreal.	2026-12-09T07:02:32
\.


--
-- Data for Name: meal_completions; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public.meal_completions (id, member_id, item_id, completed_date, created_at) FROM stdin;
\.


--
-- Data for Name: meal_plan_items; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public.meal_plan_items (id, member_id, meal_slot, title, items_description, calories, protein_g, carbs_g, fats_g, sort_order) FROM stdin;
1	\N	Breakfast	High-Protein Morning Fuel	Oats + 3 Egg Whites / 150g Paneer + 1 Banana + Black Coffee	450	32	48	12	1
2	\N	Pre-Workout	Clean Energy Boost	1 Apple or 2 Dates + 5 Almonds (30 min before gym)	160	3	28	4	2
3	\N	Lunch	Balanced Muscle Builder	150g Grilled Chicken / Tofu + 150g Brown Rice + Mixed Salad + Dal	580	42	62	14	3
4	\N	Post-Workout	Fast Recovery Shake	1 Scoop Whey Isolate (or Soya Isolate) in Water + 100g Papaya	190	26	14	2	4
5	\N	Dinner	Light Lean Repair	150g Paneer / Fish + Sautéed Broccoli, Zucchini & 1 Multigrain Roti	420	34	30	14	5
\.


--
-- Data for Name: member_progress_logs; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public.member_progress_logs (id, member_id, log_date, weight_kg, water_liters, notes, created_at) FROM stdin;
\.


--
-- Data for Name: member_queries; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public.member_queries (id, member_id, subject, category, message, status, admin_reply, replied_at, created_at) FROM stdin;
1	1	Post-workout protein timing	diet	Coach, should I take my whey shake immediately after lifting or with dinner?	replied	Take your shake within 30-45 minutes post-workout with water, and keep dinner high in whole-food protein!	2026-12-09T07:02:32	2026-12-09T07:02:32
\.


--
-- Data for Name: members; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public.members (id, member_code, full_name, phone, email, gender, goal, plan_id, subscription_start, subscription_end, status, whatsapp_opt_in, notes, pin_hash, weekly_workout_target, weekly_goal_note, current_weight_kg, target_weight_kg, oauth_provider, oauth_subject, created_at, updated_at) FROM stdin;
1	GYM-1001	Aarav Sharma	+919876543210	aarav@example.com	male	Muscle Gain	2	2026-10-20	2027-01-18	active	1	Morning 6:30 AM batch	$2a$08$zekjOSIh5pKHYeM6L3agAuRmp1bY1eBQkBl7JbMytTptOS9QAahrO	5	Train consistently 5 days this week	\N	\N			2026-12-09T07:02:32	2026-12-09T07:02:32
2	GYM-1002	Priya Nair	+919820112233	priya@example.com	female	Fat Loss & Stamina	1	2026-11-13	2026-12-13	active	1	Prefers HIIT + strength circuit	$2a$08$zekjOSIh5pKHYeM6L3agAuRmp1bY1eBQkBl7JbMytTptOS9QAahrO	5	Train consistently 5 days this week	\N	\N			2026-12-09T07:02:32	2026-12-09T07:02:32
3	GYM-1003	Rohan Verma	+919811445566	rohan@example.com	male	Strength & Powerlifting	1	2026-11-11	2026-12-11	active	1	Evening 7 PM lifter	$2a$08$zekjOSIh5pKHYeM6L3agAuRmp1bY1eBQkBl7JbMytTptOS9QAahrO	5	Train consistently 5 days this week	\N	\N			2026-12-09T07:02:32	2026-12-09T07:02:32
4	GYM-1004	Sneha Patel	+919765009988	sneha@example.com	female	Core & Mobility	3	2026-06-12	2026-12-09	active	1	Asks for annual upgrade quote	$2a$08$zekjOSIh5pKHYeM6L3agAuRmp1bY1eBQkBl7JbMytTptOS9QAahrO	5	Train consistently 5 days this week	\N	\N			2026-12-09T07:02:32	2026-12-09T07:02:32
5	GYM-1005	Kabir Mehta	+919900112244	kabir@example.com	male	Athletic Conditioning	4	2026-08-11	2027-08-11	active	1	Annual VIP member	$2a$08$zekjOSIh5pKHYeM6L3agAuRmp1bY1eBQkBl7JbMytTptOS9QAahrO	5	Train consistently 5 days this week	\N	\N			2026-12-09T07:02:32	2026-12-09T07:02:32
6	GYM-1006	Ananya Iyer	+919845667788	ananya@example.com	female	General Fitness	1	2026-11-06	2026-12-06	active	1	Follow up for renewal	$2a$08$zekjOSIh5pKHYeM6L3agAuRmp1bY1eBQkBl7JbMytTptOS9QAahrO	5	Train consistently 5 days this week	\N	\N			2026-12-09T07:02:32	2026-12-09T07:02:32
7	GYM-1007	Devansh Kulkarni	+919822334455	devansh@example.com	male	Lean Bulk	2	2026-09-13	2026-12-12	active	1	Consistent 5x/week attendee	$2a$08$zekjOSIh5pKHYeM6L3agAuRmp1bY1eBQkBl7JbMytTptOS9QAahrO	5	Train consistently 5 days this week	\N	\N			2026-12-09T07:02:32	2026-12-09T07:02:32
\.


--
-- Data for Name: motivation_templates; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public.motivation_templates (id, title, category, message_template, is_active, created_at) FROM stdin;
1	Morning Ignition	morning	Good morning {{name}}! Welcome to a brand-new day at {{gymName}}. Every rep counts toward your {{goal}} goal. Streak: {{streak}} days!	1	2026-12-09T07:02:32
2	Consistency Beats Intensity	consistency	Hey {{name}}, champions are built on the days they almost skipped. Keep your {{streak}}-day momentum alive at {{gymName}} today!	1	2026-12-09T07:02:32
3	Heavy Day Mindset	strength	Rise and grind, {{name}}! Your only competition today is yesterday's version of you. See you on the floor at {{gymName}}!	1	2026-12-09T07:02:32
4	Smart Recovery	recovery	Hi {{name}}! Hydrate well, hit your protein target, and stretch after your session. {{gymName}} is rooting for your {{goal}} journey!	1	2026-12-09T07:02:32
5	Streak Milestone Push	milestone	Unstoppable energy, {{name}}! You're at a {{streak}}-day streak. Show up today and make yourself proud at {{gymName}}!	1	2026-12-09T07:02:32
\.


--
-- Data for Name: payments; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public.payments (id, member_id, plan_id, amount, payment_method, period_start, period_end, paid_at, notes) FROM stdin;
1	1	2	4000	upi	2026-10-20	2027-01-18	2026-10-20T10:00:00	Initial membership enrollment
2	2	1	1500	upi	2026-11-13	2026-12-13	2026-11-13T10:00:00	Initial membership enrollment
3	3	1	1500	upi	2026-11-11	2026-12-11	2026-11-11T10:00:00	Initial membership enrollment
4	4	3	7500	upi	2026-06-12	2026-12-09	2026-06-12T10:00:00	Initial membership enrollment
5	5	4	13500	upi	2026-08-11	2027-08-11	2026-08-11T10:00:00	Initial membership enrollment
6	6	1	1500	upi	2026-11-06	2026-12-06	2026-11-06T10:00:00	Initial membership enrollment
7	7	2	4000	upi	2026-09-13	2026-12-12	2026-09-13T10:00:00	Initial membership enrollment
\.


--
-- Data for Name: plans; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public.plans (id, name, duration_days, price, description, is_active, created_at) FROM stdin;
1	Monthly Pro	30	1500	Full gym floor + cardio + daily WhatsApp coaching	1	2026-12-09T07:02:32
2	Quarterly Transformation	90	4000	3-month strength & conditioning + diet check-ins	1	2026-12-09T07:02:32
3	Half-Yearly Elite	180	7500	6-month unlimited access + body composition scans	1	2026-12-09T07:02:32
4	Annual Champion	365	13500	Full year VIP access + 4 guest passes	1	2026-12-09T07:02:32
\.


--
-- Data for Name: settings; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public.settings (key, value, updated_at) FROM stdin;
announcement_scheduler_enabled	true	2026-12-09T07:02:32
currency_symbol	₹	2026-12-09T07:02:32
daily_greeting_enabled	true	2026-12-09T07:02:32
daily_greeting_time	07:00	2026-12-09T07:02:32
github_client_id		2026-12-09T07:02:32
github_client_secret		2026-12-09T07:02:32
google_client_id		2026-12-09T07:02:32
google_client_secret		2026-12-09T07:02:32
gym_name	IronPulse Fitness	2026-12-09T07:02:32
renewal_alert_days_before	4	2026-12-09T07:02:32
renewal_alert_enabled	true	2026-12-09T07:02:32
renewal_alert_time	09:00	2026-12-09T07:02:32
twilio_account_sid		2026-12-09T07:02:32
twilio_auth_token		2026-12-09T07:02:32
twilio_whatsapp_from		2026-12-09T07:02:32
whatsapp_access_token		2026-12-09T07:02:32
whatsapp_phone_number_id		2026-12-09T07:02:32
whatsapp_provider	simulator	2026-12-09T07:02:32
\.


--
-- Data for Name: users; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public.users (id, name, email, password_hash, role, oauth_provider, oauth_subject, created_at) FROM stdin;
1	Coach Vikram	admin@ironpulse.fit	$2a$11$HY6oirZuFNhUFdSbzugplew7vj5/HC5DzUiUQH2qC7SCuSMZImShm	admin			2026-12-09T07:02:32
\.


--
-- Data for Name: whatsapp_logs; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public.whatsapp_logs (id, member_id, recipient_name, recipient_phone, message_type, message_body, provider, status, external_message_id, error_message, dedupe_key, announcement_id, created_at) FROM stdin;
1	1	Aarav Sharma	+919876543210	daily_greeting	Good morning Aarav Sharma! Welcome to a brand-new day at IronPulse Fitness. Every rep counts toward your Muscle Gain goal. Streak: 4 days!	simulator	delivered	sim_seed_001		\N	\N	2026-12-09T07:02:32
2	7	Devansh Kulkarni	+919822334455	daily_greeting	Hey Devansh Kulkarni, champions are built on the days they almost skipped. Keep your 0-day momentum alive at IronPulse Fitness today!	simulator	delivered	sim_16c8bd88848e		daily_greeting:7:2026-12-09	\N	2026-12-09T07:03:35
3	5	Kabir Mehta	+919900112244	daily_greeting	Unstoppable energy, Kabir Mehta! You're at a 1-day streak. Show up today and make yourself proud at IronPulse Fitness!	simulator	delivered	sim_15af1349887f		daily_greeting:5:2026-12-09	\N	2026-12-09T07:03:35
4	4	Sneha Patel	+919765009988	daily_greeting	Hi Sneha Patel! Hydrate well, hit your protein target, and stretch after your session. IronPulse Fitness is rooting for your Core & Mobility journey!	simulator	delivered	sim_cbcae1726d24		daily_greeting:4:2026-12-09	\N	2026-12-09T07:03:35
5	3	Rohan Verma	+919811445566	daily_greeting	Rise and grind, Rohan Verma! Your only competition today is yesterday's version of you. See you on the floor at IronPulse Fitness!	simulator	delivered	sim_331d84d3b019		daily_greeting:3:2026-12-09	\N	2026-12-09T07:03:35
6	2	Priya Nair	+919820112233	daily_greeting	Hey Priya Nair, champions are built on the days they almost skipped. Keep your 2-day momentum alive at IronPulse Fitness today!	simulator	delivered	sim_5278b3721b6f		daily_greeting:2:2026-12-09	\N	2026-12-09T07:03:35
7	1	Aarav Sharma	+919876543210	daily_greeting	Good morning Aarav Sharma! Welcome to a brand-new day at IronPulse Fitness. Every rep counts toward your Muscle Gain goal. Streak: 4 days!	simulator	delivered	sim_12d593bcd727		daily_greeting:1:2026-12-09	\N	2026-12-09T07:03:35
\.


--
-- Data for Name: workout_completions; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public.workout_completions (id, member_id, item_id, completed_date, created_at) FROM stdin;
\.


--
-- Data for Name: workout_plan_items; Type: TABLE DATA; Schema: public; Owner: -
--

COPY public.workout_plan_items (id, member_id, day_label, focus_title, exercise_name, sets_reps, rest_seconds, notes, sort_order) FROM stdin;
1	\N	Daily	Full Body Strength & Core	Dynamic Mobility & Warm-Up	8 min	30	Arm circles, hip openers & brisk incline walk	1
2	\N	Daily	Full Body Strength & Core	Barbell / Dumbbell Goblet Squat	4 × 10 reps	90	Controlled 3-second eccentric, drive through heels	2
3	\N	Daily	Full Body Strength & Core	Incline Dumbbell Chest Press	4 × 10–12 reps	75	Keep shoulder blades retracted	3
4	\N	Daily	Full Body Strength & Core	Lat Pulldown / Assisted Pull-Ups	3 × 12 reps	60	Full stretch at top, squeeze lats at bottom	4
5	\N	Daily	Full Body Strength & Core	Dumbbell Romanian Deadlift	3 × 12 reps	75	Hinge at hips with neutral spine	5
6	\N	Daily	Full Body Strength & Core	Plank Hold & Hanging Knee Raises	3 × 45 sec	45	Brace core tightly	6
\.


--
-- Name: announcements_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.announcements_id_seq', 2, true);


--
-- Name: attendance_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.attendance_id_seq', 7, true);


--
-- Name: community_messages_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.community_messages_id_seq', 2, true);


--
-- Name: meal_completions_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.meal_completions_id_seq', 1, false);


--
-- Name: meal_plan_items_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.meal_plan_items_id_seq', 5, true);


--
-- Name: member_progress_logs_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.member_progress_logs_id_seq', 1, false);


--
-- Name: member_queries_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.member_queries_id_seq', 1, true);


--
-- Name: members_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.members_id_seq', 7, true);


--
-- Name: motivation_templates_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.motivation_templates_id_seq', 5, true);


--
-- Name: payments_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.payments_id_seq', 7, true);


--
-- Name: plans_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.plans_id_seq', 4, true);


--
-- Name: users_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.users_id_seq', 1, true);


--
-- Name: whatsapp_logs_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.whatsapp_logs_id_seq', 7, true);


--
-- Name: workout_completions_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.workout_completions_id_seq', 1, false);


--
-- Name: workout_plan_items_id_seq; Type: SEQUENCE SET; Schema: public; Owner: -
--

SELECT pg_catalog.setval('public.workout_plan_items_id_seq', 6, true);


--
-- Name: announcements PK_announcements; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.announcements
    ADD CONSTRAINT "PK_announcements" PRIMARY KEY (id);


--
-- Name: attendance PK_attendance; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.attendance
    ADD CONSTRAINT "PK_attendance" PRIMARY KEY (id);


--
-- Name: community_likes PK_community_likes; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.community_likes
    ADD CONSTRAINT "PK_community_likes" PRIMARY KEY (message_id, member_id);


--
-- Name: community_messages PK_community_messages; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.community_messages
    ADD CONSTRAINT "PK_community_messages" PRIMARY KEY (id);


--
-- Name: meal_completions PK_meal_completions; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.meal_completions
    ADD CONSTRAINT "PK_meal_completions" PRIMARY KEY (id);


--
-- Name: meal_plan_items PK_meal_plan_items; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.meal_plan_items
    ADD CONSTRAINT "PK_meal_plan_items" PRIMARY KEY (id);


--
-- Name: member_progress_logs PK_member_progress_logs; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.member_progress_logs
    ADD CONSTRAINT "PK_member_progress_logs" PRIMARY KEY (id);


--
-- Name: member_queries PK_member_queries; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.member_queries
    ADD CONSTRAINT "PK_member_queries" PRIMARY KEY (id);


--
-- Name: members PK_members; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.members
    ADD CONSTRAINT "PK_members" PRIMARY KEY (id);


--
-- Name: motivation_templates PK_motivation_templates; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.motivation_templates
    ADD CONSTRAINT "PK_motivation_templates" PRIMARY KEY (id);


--
-- Name: payments PK_payments; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.payments
    ADD CONSTRAINT "PK_payments" PRIMARY KEY (id);


--
-- Name: plans PK_plans; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.plans
    ADD CONSTRAINT "PK_plans" PRIMARY KEY (id);


--
-- Name: settings PK_settings; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.settings
    ADD CONSTRAINT "PK_settings" PRIMARY KEY (key);


--
-- Name: users PK_users; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.users
    ADD CONSTRAINT "PK_users" PRIMARY KEY (id);


--
-- Name: whatsapp_logs PK_whatsapp_logs; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.whatsapp_logs
    ADD CONSTRAINT "PK_whatsapp_logs" PRIMARY KEY (id);


--
-- Name: workout_completions PK_workout_completions; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.workout_completions
    ADD CONSTRAINT "PK_workout_completions" PRIMARY KEY (id);


--
-- Name: workout_plan_items PK_workout_plan_items; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.workout_plan_items
    ADD CONSTRAINT "PK_workout_plan_items" PRIMARY KEY (id);


--
-- Name: IX_attendance_attendance_date; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_attendance_attendance_date" ON public.attendance USING btree (attendance_date);


--
-- Name: IX_attendance_member_id_attendance_date; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX "IX_attendance_member_id_attendance_date" ON public.attendance USING btree (member_id, attendance_date);


--
-- Name: IX_meal_completions_member_id_item_id_completed_date; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX "IX_meal_completions_member_id_item_id_completed_date" ON public.meal_completions USING btree (member_id, item_id, completed_date);


--
-- Name: IX_member_queries_member_id; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_member_queries_member_id" ON public.member_queries USING btree (member_id);


--
-- Name: IX_members_member_code; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX "IX_members_member_code" ON public.members USING btree (member_code);


--
-- Name: IX_members_plan_id; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_members_plan_id" ON public.members USING btree (plan_id);


--
-- Name: IX_members_subscription_end; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_members_subscription_end" ON public.members USING btree (subscription_end);


--
-- Name: IX_payments_member_id; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_payments_member_id" ON public.payments USING btree (member_id);


--
-- Name: IX_payments_plan_id; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "IX_payments_plan_id" ON public.payments USING btree (plan_id);


--
-- Name: IX_plans_name; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX "IX_plans_name" ON public.plans USING btree (name);


--
-- Name: IX_users_email; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX "IX_users_email" ON public.users USING btree (email);


--
-- Name: IX_whatsapp_logs_dedupe_key; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX "IX_whatsapp_logs_dedupe_key" ON public.whatsapp_logs USING btree (dedupe_key);


--
-- Name: IX_workout_completions_member_id_item_id_completed_date; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX "IX_workout_completions_member_id_item_id_completed_date" ON public.workout_completions USING btree (member_id, item_id, completed_date);


--
-- Name: idx_announcements_status_sched; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX idx_announcements_status_sched ON public.announcements USING btree (status, scheduled_at);


--
-- Name: idx_attendance_date; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX idx_attendance_date ON public.attendance USING btree (attendance_date);


--
-- Name: idx_members_sub_end; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX idx_members_sub_end ON public.members USING btree (subscription_end);


--
-- Name: idx_whatsapp_logs_created; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX idx_whatsapp_logs_created ON public.whatsapp_logs USING btree (created_at DESC);


--
-- Name: attendance FK_attendance_members_member_id; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.attendance
    ADD CONSTRAINT "FK_attendance_members_member_id" FOREIGN KEY (member_id) REFERENCES public.members(id) ON DELETE CASCADE;


--
-- Name: member_queries FK_member_queries_members_member_id; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.member_queries
    ADD CONSTRAINT "FK_member_queries_members_member_id" FOREIGN KEY (member_id) REFERENCES public.members(id) ON DELETE CASCADE;


--
-- Name: members FK_members_plans_plan_id; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.members
    ADD CONSTRAINT "FK_members_plans_plan_id" FOREIGN KEY (plan_id) REFERENCES public.plans(id);


--
-- Name: payments FK_payments_members_member_id; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.payments
    ADD CONSTRAINT "FK_payments_members_member_id" FOREIGN KEY (member_id) REFERENCES public.members(id) ON DELETE CASCADE;


--
-- Name: payments FK_payments_plans_plan_id; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.payments
    ADD CONSTRAINT "FK_payments_plans_plan_id" FOREIGN KEY (plan_id) REFERENCES public.plans(id);


--
-- PostgreSQL database dump complete
--

\unrestrict dObUFzt1cbWxrczJX2NVkY386rRUm6RPRfuY9MjJX5lk80lZ0evkPc4csjAI14B


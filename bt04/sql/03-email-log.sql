-- sql/03-email-log.sql: one row per registration whose confirmation email was sent.
-- The email worker inserts here before it commits the Kafka offset; the primary key makes
-- a second delivery of the same event a no-op (idempotent consumer).
CREATE TABLE email_log (
  registration_id INT PRIMARY KEY REFERENCES registrations (id),
  sent_at         TIMESTAMPTZ NOT NULL DEFAULT now()
);

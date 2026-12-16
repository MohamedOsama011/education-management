-- Local development databases.
-- The application database is created by POSTGRES_DB; the integration-test database is added
-- here so tests never share the application database. No application schema is created.

CREATE DATABASE education_management_test;

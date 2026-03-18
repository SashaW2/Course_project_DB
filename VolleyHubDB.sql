-- =============================================
-- 1. СОЗДАНИЕ PDB
-- =============================================

-- 1.1 Создаем новую PDB
CREATE PLUGGABLE DATABASE VolleyHub_pdb
ADMIN USER pdb_admin IDENTIFIED BY "2006"
FILE_NAME_CONVERT=('pdbseed', 'VolleyHub')
STORAGE UNLIMITED;

-- 1.2 Открываем PDB
ALTER PLUGGABLE DATABASE VolleyHub_pdb OPEN;
ALTER PLUGGABLE DATABASE VolleyHub_pdb SAVE STATE;

-- =============================================
-- 2. ПЕРЕКЛЮЧЕНИЕ В PDB И СОЗДАНИЕ TABLESPACE
-- =============================================

-- 2.1 Переключаемся в контекст PDB
ALTER SESSION SET CONTAINER = VolleyHub_pdb;

-- 2.2 Создаем tablespace для данных
CREATE TABLESPACE volleyhub_data 
DATAFILE 'volleyhub_data.dbf' 
SIZE 200M AUTOEXTEND ON NEXT 100M MAXSIZE UNLIMITED
EXTENT MANAGEMENT LOCAL
SEGMENT SPACE MANAGEMENT AUTO;

-- 2.3 Создаем tablespace для временных данных
CREATE TEMPORARY TABLESPACE volleyhub_temp
TEMPFILE 'volleyhub_temp.dbf'
SIZE 100M AUTOEXTEND ON NEXT 50M;

-- =============================================
-- 3. СОЗДАНИЕ ПОЛЬЗОВАТЕЛЯ ПРИЛОЖЕНИЯ
-- =============================================

-- 3.1 Создаем пользователя для приложения
CREATE USER VolleyHub_app IDENTIFIED BY "2006"
DEFAULT TABLESPACE volleyhub_data
QUOTA UNLIMITED ON volleyhub_data
TEMPORARY TABLESPACE volleyhub_temp;

-- 3.2 Даем права пользователю
GRANT CREATE SESSION TO VolleyHub_app;
GRANT CREATE TABLE TO VolleyHub_app;
GRANT CREATE SEQUENCE TO VolleyHub_app;
GRANT CREATE VIEW TO VolleyHub_app;
GRANT CREATE PROCEDURE TO VolleyHub_app;
GRANT CREATE TRIGGER TO VolleyHub_app;
GRANT CREATE TYPE TO VolleyHub_app;
GRANT UNLIMITED TABLESPACE TO VolleyHub_app;
GRANT CREATE ANY TABLE TO VolleyHub_app;
GRANT CREATE ANY SEQUENCE TO VolleyHub_app;
GRANT CREATE ANY INDEX TO VolleyHub_app;
GRANT DROP ANY TABLE TO VolleyHub_app;
GRANT CREATE PUBLIC SYNONYM TO VolleyHub_app;
GRANT DROP PUBLIC SYNONYM TO VolleyHub_app;

-- =============================================
-- 4. ПЕРЕКЛЮЧЕНИЕ НА ПОЛЬЗОВАТЕЛЯ ПРИЛОЖЕНИЯ
-- =============================================

-- 4.1 Даем права на создание объектов от имени SYS
GRANT CREATE ANY TABLE TO VolleyHub_app;
GRANT CREATE ANY SEQUENCE TO VolleyHub_app;
GRANT CREATE ANY INDEX TO VolleyHub_app;

-- 4.2 Создаем таблицу пользователей
CREATE TABLE VolleyHub_app.Users (
    Id NUMBER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    Name NVARCHAR2(200) NOT NULL,
    Email NVARCHAR2(200) NOT NULL UNIQUE,
    Phone NVARCHAR2(40),
    GameLevel NUMBER DEFAULT 0 NOT NULL,
    Password NVARCHAR2(200) NOT NULL,
    Language NUMBER DEFAULT 0 NOT NULL,
    Theme NUMBER DEFAULT 0 NOT NULL,
    IsBlocked NUMBER(1) DEFAULT 0 NOT NULL,
    CreatedDate TIMESTAMP DEFAULT CURRENT_TIMESTAMP NOT NULL,
    CONSTRAINT chk_theme CHECK (Theme IN (0, 1)),
    CONSTRAINT chk_isblocked CHECK (IsBlocked IN (0, 1))
);

CREATE INDEX VolleyHub_app.idx_users_gamedetails ON VolleyHub_app.Users(GameLevel, IsBlocked);

-- 4.3 Таблица объявлений
CREATE TABLE VolleyHub_app.Adverts (
    Id NUMBER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    Address NVARCHAR2(400) NOT NULL,
    EventDate DATE NOT NULL,
    StartTime TIMESTAMP NOT NULL,
    EndTime TIMESTAMP NOT NULL,
    GameLevel NUMBER NOT NULL,
    Cost NUMBER(9,2) NOT NULL,
    PeopleCount NUMBER NOT NULL,
    Description NCLOB,
    UserId NUMBER NOT NULL,
    CreatedDate TIMESTAMP DEFAULT CURRENT_TIMESTAMP NOT NULL,
    TwoHourNotificationSent NUMBER(1) DEFAULT 0 NOT NULL,
    Status NUMBER(1) DEFAULT 0 NOT NULL,
    CONSTRAINT fk_adverts_user FOREIGN KEY (UserId) REFERENCES VolleyHub_app.Users(Id) ON DELETE CASCADE,
    CONSTRAINT chk_adverts_cost CHECK (Cost >= 0),
    CONSTRAINT chk_adverts_people CHECK (PeopleCount > 0),
    CONSTRAINT chk_adverts_status CHECK (Status IN (0, 1, 2)),
    CONSTRAINT chk_notification_sent CHECK (TwoHourNotificationSent IN (0, 1))
);

CREATE INDEX VolleyHub_app.idx_adverts_dates ON VolleyHub_app.Adverts(EventDate, StartTime);
CREATE INDEX VolleyHub_app.idx_adverts_location ON VolleyHub_app.Adverts(Address);
CREATE INDEX VolleyHub_app.idx_adverts_user ON VolleyHub_app.Adverts(UserId);
CREATE INDEX VolleyHub_app.idx_adverts_status ON VolleyHub_app.Adverts(Status, EventDate);

-- 4.4 Таблица участников объявлений
CREATE TABLE VolleyHub_app.AdvertParticipants (
    Id NUMBER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    AdvertId NUMBER NOT NULL,
    UserId NUMBER NOT NULL,
    JoinStatus NUMBER(1) DEFAULT 0 NOT NULL,
    JoinedDate TIMESTAMP DEFAULT CURRENT_TIMESTAMP NOT NULL,
    CONSTRAINT fk_participants_advert FOREIGN KEY (AdvertId) REFERENCES VolleyHub_app.Adverts(Id) ON DELETE CASCADE,
    CONSTRAINT fk_participants_user FOREIGN KEY (UserId) REFERENCES VolleyHub_app.Users(Id) ON DELETE CASCADE,
    CONSTRAINT unq_participants UNIQUE (AdvertId, UserId),
    CONSTRAINT chk_joinstatus CHECK (JoinStatus IN (0, 1, 2))
);

CREATE INDEX VolleyHub_app.idx_participants_advert ON VolleyHub_app.AdvertParticipants(AdvertId, JoinStatus);
CREATE INDEX VolleyHub_app.idx_participants_user ON VolleyHub_app.AdvertParticipants(UserId, JoinedDate);

-- 4.5 Таблица подписчиков на объявления
CREATE TABLE VolleyHub_app.AdvertSubscribers (
    Id NUMBER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    AdvertId NUMBER NOT NULL,
    UserId NUMBER NOT NULL,
    SubscribedDate TIMESTAMP DEFAULT CURRENT_TIMESTAMP NOT NULL,
    CONSTRAINT fk_subscribers_advert FOREIGN KEY (AdvertId) REFERENCES VolleyHub_app.Adverts(Id) ON DELETE CASCADE,
    CONSTRAINT fk_subscribers_user FOREIGN KEY (UserId) REFERENCES VolleyHub_app.Users(Id) ON DELETE CASCADE,
    CONSTRAINT unq_subscribers UNIQUE (AdvertId, UserId)
);

CREATE INDEX VolleyHub_app.idx_subscribers_advert ON VolleyHub_app.AdvertSubscribers(AdvertId);
CREATE INDEX VolleyHub_app.idx_subscribers_user ON VolleyHub_app.AdvertSubscribers(UserId);

-- 4.6 Таблица уведомлений
CREATE TABLE VolleyHub_app.Notifications (
    Id NUMBER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    Text NVARCHAR2(1000) NOT NULL,
    CreatedDate TIMESTAMP DEFAULT CURRENT_TIMESTAMP NOT NULL,
    UserId NUMBER NOT NULL,
    IsRead NUMBER(1) DEFAULT 0 NOT NULL,
    NotificationType NUMBER(1) DEFAULT 0 NOT NULL,
    RelatedAdvertId NUMBER,
    CONSTRAINT fk_notifications_user FOREIGN KEY (UserId) REFERENCES VolleyHub_app.Users(Id) ON DELETE CASCADE,
    CONSTRAINT fk_notifications_advert FOREIGN KEY (RelatedAdvertId) REFERENCES VolleyHub_app.Adverts(Id) ON DELETE SET NULL,
    CONSTRAINT chk_isread CHECK (IsRead IN (0, 1)),
    CONSTRAINT chk_notification_type CHECK (NotificationType IN (0, 1, 2))
);

CREATE INDEX VolleyHub_app.idx_notifications_user ON VolleyHub_app.Notifications(UserId, IsRead);
CREATE INDEX VolleyHub_app.idx_notifications_date ON VolleyHub_app.Notifications(CreatedDate);
CREATE INDEX VolleyHub_app.idx_notifications_advert ON VolleyHub_app.Notifications(RelatedAdvertId);

-- =============================================
-- 5. СОЗДАНИЕ ПОСЛЕДОВАТЕЛЬНОСТЕЙ
-- =============================================
CREATE SEQUENCE VolleyHub_app.users_seq START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE VolleyHub_app.adverts_seq START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE VolleyHub_app.notifications_seq START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE VolleyHub_app.participants_seq START WITH 1 INCREMENT BY 1 NOCACHE;
CREATE SEQUENCE VolleyHub_app.subscribers_seq START WITH 1 INCREMENT BY 1 NOCACHE;

-- =============================================
-- 6. СОЗДАНИЕ СИНОНИМОВ
-- =============================================
CREATE PUBLIC SYNONYM users_syn FOR VolleyHub_app.Users;
CREATE PUBLIC SYNONYM adverts_syn FOR VolleyHub_app.Adverts;
CREATE PUBLIC SYNONYM notifications_syn FOR VolleyHub_app.Notifications;
CREATE PUBLIC SYNONYM participants_syn FOR VolleyHub_app.AdvertParticipants;
CREATE PUBLIC SYNONYM subscribers_syn FOR VolleyHub_app.AdvertSubscribers;
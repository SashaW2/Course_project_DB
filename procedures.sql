-- =============================================
-- 1. ДОБАВЛЕНИЕ РОЛЕЙ И ПРАВ ДОСТУПА (SYS)
-- =============================================

-- Переключаемся в контекст PDB (если нужно)
ALTER SESSION SET CONTAINER = VolleyHub_pdb;

-- 1.1 Создаем роли
CREATE ROLE guest_role;
CREATE ROLE user_role; 
CREATE ROLE admin_role;

-- 1.2 Создаем пользователя для неавторизованных гостей
CREATE USER app_guest IDENTIFIED BY "guest_2024"
DEFAULT TABLESPACE volleyhub_data
TEMPORARY TABLESPACE volleyhub_temp;

-- 1.3 Даем права гостю
GRANT CREATE SESSION TO app_guest;
GRANT guest_role TO app_guest;

-- 1.4 Создаем синонимы для гостя
CREATE PUBLIC SYNONYM guest_users_syn FOR VolleyHub_app.Users;
CREATE PUBLIC SYNONYM guest_adverts_syn FOR VolleyHub_app.Adverts;

-- 1.5 Даем минимальные права на чтение гостям
GRANT SELECT ON VolleyHub_app.Users TO guest_role;
GRANT SELECT ON VolleyHub_app.Adverts TO guest_role;
GRANT SELECT ON VolleyHub_app.AdvertParticipants TO guest_role;
GRANT SELECT ON VolleyHub_app.AdvertSubscribers TO guest_role;
GRANT SELECT ON VolleyHub_app.Notifications TO guest_role;

-- 1.6 Даем полные права пользователю приложения
GRANT user_role TO VolleyHub_app;
GRANT admin_role TO VolleyHub_app;

-- =============================================
-- 2. МОДИФИКАЦИЯ ТАБЛИЦЫ ПОЛЬЗОВАТЕЛЕЙ ДЛЯ РОЛЕЙ
-- =============================================

-- 2.1 Добавляем колонку роли в таблицу пользователей
ALTER TABLE VolleyHub_app.Users 
ADD Role NUMBER(1) DEFAULT 1 NOT NULL 
ADD CONSTRAINT chk_user_role CHECK (Role IN (-1, 0, 1, 2));

COMMENT ON COLUMN VolleyHub_app.Users.Role IS '-1=super_admin, 0=admin, 1=user, 2=guest';

-- 2.2 Создаем индекс для поиска по ролям
CREATE INDEX VolleyHub_app.idx_users_role ON VolleyHub_app.Users(Role, IsBlocked);

-- 2.3 Добавляем администратора по умолчанию
-- Создаем администратора в базе данных
INSERT INTO VolleyHub_app.Users (
    Name, Email, Phone, Password, GameLevel, Language, Theme, IsBlocked, Role, CreatedDate
) VALUES (
    'Администратор', 
    'admin@mail.ru',
    '+375 11 111-11-11',
    -- Пароль '11111111' захешированный через BCrypt
    '$2a$11$oypV2hi3xxa4AstuZFHQg.GjthwnkavKaw.xNKVC0mBVSyoqz14q6',
    5, -- GameLevel D4Plus
    0, -- Russian
    0, -- Light theme
    0, -- Not blocked
    0, -- Role = admin
    SYSDATE
);
commit;

-- добавлем главного администратора
INSERT INTO VolleyHub_app.Users (
    Name, Email, Phone, Password, GameLevel, Language, Theme, IsBlocked, Role, CreatedDate
) VALUES (
    'Главный администратор', 
    'super_admin@mail.ru', 
    '+375 11 111-11-11',
    -- Пароль '11111111' захешированный через BCrypt
    '$2a$11$oypV2hi3xxa4AstuZFHQg.GjthwnkavKaw.xNKVC0mBVSyoqz14q6',
    5, -- GameLevel D4Plus
    0, -- Russian
    0, -- Light theme
    0, -- Not blocked
    -1, -- Role = super_admin
    SYSDATE
);
commit;

-- =============================================
-- 3. ПАКЕТЫ ДЛЯ РАБОТЫ С РОЛЯМИ И АУТЕНТИФИКАЦИЕЙ
-- =============================================

CREATE OR REPLACE PACKAGE VolleyHub_app.Auth_Package AS
    -- Аутентификация пользователя
    FUNCTION AuthenticateUser(
        p_email IN NVARCHAR2,
        p_password IN NVARCHAR2
    ) RETURN NUMBER;
    
    -- Получение роли пользователя
    FUNCTION GetUserRole(
        p_user_id IN NUMBER
    ) RETURN NUMBER;
    
    -- Проверка прав доступа
    FUNCTION CheckPermission(
        p_user_id IN NUMBER,
        p_required_role IN NUMBER
    ) RETURN BOOLEAN;
    
    -- Создание нового пользователя
    PROCEDURE CreateUser(
        p_name IN NVARCHAR2,
        p_email IN NVARCHAR2,
        p_phone IN NVARCHAR2,
        p_game_level IN NUMBER,
        p_password IN NVARCHAR2,
        p_language IN NUMBER DEFAULT 0,
        p_theme IN NUMBER DEFAULT 0,
        p_user_id OUT NUMBER,
        p_current_user_id IN NUMBER DEFAULT 0
    );
    
    PROCEDURE UpdateUser(
        p_id IN NUMBER,
        p_name IN NVARCHAR2,
        p_email IN NVARCHAR2,
        p_phone IN NVARCHAR2,
        p_game_level IN NUMBER,
        p_password IN NVARCHAR2,
        p_language IN NUMBER,
        p_theme IN NUMBER
    );
    
END Auth_Package;
/

CREATE OR REPLACE PACKAGE BODY VolleyHub_app.Auth_Package AS
    
    FUNCTION AuthenticateUser(
        p_email IN NVARCHAR2,
        p_password IN NVARCHAR2
    ) RETURN NUMBER
    IS
        v_user_id NUMBER;
        v_stored_password NVARCHAR2(200);
        v_is_blocked NUMBER;
    BEGIN
        
        -- Поиск пользователя по email
        SELECT Id, Password, IsBlocked 
        INTO v_user_id, v_stored_password, v_is_blocked
        FROM VolleyHub_app.Users 
        WHERE Email = p_email;
        
        -- Проверка блокировки
        IF v_is_blocked = 1 THEN
            RETURN -2; -- код для заблокированного пользователя
        END IF;
        
        -- Проверка пароля (BCrypt совместимость)
        -- В реальной реализации нужна функция для проверки BCrypt хеша
        -- Для простоты используем прямое сравнение
        IF v_stored_password = p_password THEN
            RETURN v_user_id;
        ELSE
            RETURN 0; -- неверный пароль
        END IF;
        
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RETURN 0; -- пользователь не найден
        WHEN OTHERS THEN
            RETURN -3; -- общая ошибка
    END AuthenticateUser;
    
    FUNCTION GetUserRole(
        p_user_id IN NUMBER
    ) RETURN NUMBER
    IS
        v_role NUMBER;
    BEGIN
        
        SELECT Role INTO v_role
        FROM VolleyHub_app.Users
        WHERE Id = p_user_id;
        
        RETURN v_role;
        
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RETURN 2; -- гость
    END GetUserRole;
    
    FUNCTION CheckPermission(
        p_user_id IN NUMBER,
        p_required_role IN NUMBER
    ) RETURN BOOLEAN
    IS
        v_user_role NUMBER;
    BEGIN
        v_user_role := GetUserRole(p_user_id);
        
        -- Иерархия ролей: super_admin(-1) > admin(0) > user(1) > guest(2)
        RETURN v_user_role <= p_required_role;
        
    EXCEPTION
        WHEN OTHERS THEN
            RETURN FALSE;
    END CheckPermission;
    
    PROCEDURE CreateUser(
        p_name IN NVARCHAR2,
        p_email IN NVARCHAR2,
        p_phone IN NVARCHAR2,
        p_game_level IN NUMBER,
        p_password IN NVARCHAR2,
        p_language IN NUMBER DEFAULT 0,
        p_theme IN NUMBER DEFAULT 0,
        p_user_id OUT NUMBER,
        p_current_user_id IN NUMBER DEFAULT 0
    )
    IS
        v_email_count NUMBER;
    BEGIN
        -- Проверка уникальности email
        SELECT COUNT(*) INTO v_email_count
        FROM VolleyHub_app.Users
        WHERE Email = p_email;
        
        IF v_email_count > 0 THEN
            RAISE_APPLICATION_ERROR(-20001, 'Пользователь с таким email уже существует');
        END IF;
        
        IF (GetUserRole(p_current_user_id) = -1) THEN
            -- Вставка администратора
            INSERT INTO VolleyHub_app.Users (
                Name, Email, Phone, GameLevel, Password, 
                Language, Theme, Role, IsBlocked
            ) VALUES (
                p_name, p_email, p_phone, p_game_level, p_password,
                p_language, p_theme, 0, 0
            ) RETURNING Id INTO p_user_id;
        ELSE
            -- Вставка нового пользователя
            INSERT INTO VolleyHub_app.Users (
                Name, Email, Phone, GameLevel, Password, 
                Language, Theme, Role, IsBlocked
            ) VALUES (
                p_name, p_email, p_phone, p_game_level, p_password,
                p_language, p_theme, 1, 0
            ) RETURNING Id INTO p_user_id;
        END IF;
        
    EXCEPTION
        WHEN OTHERS THEN
            RAISE;
    END CreateUser;
    
    PROCEDURE UpdateUser(
        p_id IN NUMBER,
        p_name IN NVARCHAR2,
        p_email IN NVARCHAR2,
        p_phone IN NVARCHAR2,
        p_game_level IN NUMBER,
        p_password IN NVARCHAR2,
        p_language IN NUMBER,
        p_theme IN NUMBER
    )
    IS
        v_email_count NUMBER;
        v_current_email NVARCHAR2(200);
    BEGIN
        -- Получаем текущий email пользователя
        SELECT Email INTO v_current_email
        FROM VolleyHub_app.Users
        WHERE Id = p_id;
        
        -- Если email меняется, проверяем уникальность
        IF v_current_email != p_email THEN
            SELECT COUNT(*) INTO v_email_count
            FROM VolleyHub_app.Users
            WHERE Email = p_email AND Id != p_id;
            
            IF v_email_count > 0 THEN
                RAISE_APPLICATION_ERROR(-20030, 'Пользователь с таким email уже существует');
            END IF;
        END IF;
        
        -- Обновляем пользователя
        UPDATE VolleyHub_app.Users SET
            Name = p_name,
            Email = p_email,
            Phone = p_phone,
            GameLevel = p_game_level,
            Password = p_password,
            Language = p_language,
            Theme = p_theme
        WHERE Id = p_id;
        
        IF SQL%ROWCOUNT = 0 THEN
            RAISE_APPLICATION_ERROR(-20031, 'Пользователь не найден');
        END IF;
        
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RAISE_APPLICATION_ERROR(-20031, 'Пользователь не найден');
        WHEN OTHERS THEN
            RAISE;
    END UpdateUser;
    
END Auth_Package;
/

-- =============================================
-- 4. ПАКЕТ ДЛЯ РАБОТЫ С ОБЪЯВЛЕНИЯМИ (AdvertOperations)
-- =============================================

CREATE OR REPLACE PACKAGE VolleyHub_app.AdvertOperations AS
    
    TYPE AdvertRecord IS RECORD (
        Id NUMBER,
        Address NVARCHAR2(400),
        EventDate DATE,
        StartTime TIMESTAMP,
        EndTime TIMESTAMP,
        GameLevel NUMBER,
        Cost NUMBER(9,2),
        PeopleCount NUMBER,
        Description NCLOB,
        UserId NUMBER,
        CreatedDate TIMESTAMP,
        TwoHourNotificationSent NUMBER(1),
        Status NUMBER(1)
    );
    
    TYPE AdvertTable IS TABLE OF AdvertRecord;
    
    -- Создание объявления
    PROCEDURE CreateAdvert(
        p_address IN NVARCHAR2,
        p_event_date IN DATE,
        p_start_time IN TIMESTAMP,
        p_end_time IN TIMESTAMP,
        p_game_level IN NUMBER,
        p_cost IN NUMBER,
        p_people_count IN NUMBER,
        p_description IN NCLOB,
        p_user_id IN NUMBER,
        p_advert_id OUT NUMBER
    );
    
    -- Обновление объявления
    PROCEDURE UpdateAdvert(
        p_advert_id IN NUMBER,
        p_address IN NVARCHAR2,
        p_event_date IN DATE,
        p_start_time IN TIMESTAMP,
        p_end_time IN TIMESTAMP,
        p_game_level IN NUMBER,
        p_cost IN NUMBER,
        p_people_count IN NUMBER,
        p_description IN NCLOB,
        p_user_id IN NUMBER
    );
    
    -- Удаление объявления
    PROCEDURE DeleteAdvert(
        p_advert_id IN NUMBER,
        p_user_id IN NUMBER
    );
    
    -- Получение объявления по ID
    PROCEDURE GetAdvertById(
        p_advert_id IN NUMBER,
        p_advert OUT AdvertRecord
    );
    
    -- Получение всех объявлений пользователя
    FUNCTION GetAdvertsByUser(
        p_user_id IN NUMBER DEFAULT NULL
    ) RETURN AdvertTable PIPELINED;
    
    -- Поиск объявлений по фильтрам
    FUNCTION SearchAdverts(
        p_street IN NVARCHAR2 DEFAULT NULL,
        p_search_date IN DATE DEFAULT NULL,
        p_start_time IN TIMESTAMP DEFAULT NULL,
        p_end_time IN TIMESTAMP DEFAULT NULL,
        p_game_levels IN VARCHAR2 DEFAULT NULL,
        p_min_price IN NUMBER DEFAULT NULL,
        p_max_price IN NUMBER DEFAULT NULL
    ) RETURN AdvertTable PIPELINED;
    
    FUNCTION GetParticipantsCount(
        p_advert_id IN NUMBER
    ) RETURN NUMBER;
    
    -- Получение участников объявления
    PROCEDURE GetAdvertParticipants(
        p_advert_id IN NUMBER,
        p_participants OUT SYS_REFCURSOR
    );
    
    -- Получение подписчиков объявления
    PROCEDURE GetAdvertSubscribers(
        p_advert_id IN NUMBER,
        p_subscribers OUT SYS_REFCURSOR
    );
    
    -- Вспомогательная процедура для уведомлений об изменениях
    PROCEDURE NotifyAdvertChanges(
        p_advert_id IN NUMBER,
        p_old_advert IN AdvertRecord
    );
    
END AdvertOperations;
/

CREATE OR REPLACE PACKAGE BODY VolleyHub_app.AdvertOperations AS
    
    PROCEDURE CreateAdvert(
            p_address       IN NVARCHAR2,
            p_event_date    IN DATE,
            p_start_time    IN TIMESTAMP,
            p_end_time      IN TIMESTAMP,
            p_game_level    IN NUMBER,
            p_cost          IN NUMBER,
            p_people_count  IN NUMBER,
            p_description   IN NCLOB,
            p_user_id       IN NUMBER,
            p_advert_id     OUT NUMBER
        )
    IS
        v_event_datetime      TIMESTAMP;
        v_event_end_datetime  TIMESTAMP;
        v_duration            INTERVAL DAY TO SECOND;
        v_now                 TIMESTAMP := SYSTIMESTAMP;
    BEGIN
        -- Определяем точное время начала события
        v_event_datetime := p_event_date + (p_start_time - TRUNC(p_start_time));
    
        -- Проверка временных ограничений (минимум 2 часа до начала)
        IF v_event_datetime <= v_now + INTERVAL '2' HOUR THEN
            RAISE_APPLICATION_ERROR(-20002, 'Событие должно начинаться минимум через 2 часа');
        END IF;
    
        -- Определяем точное время окончания события
        v_event_end_datetime := p_event_date + (p_end_time - TRUNC(p_end_time));
    
        -- Если окончание раньше или равно началу → событие перешло на следующий день
        IF v_event_end_datetime <= v_event_datetime THEN
            v_event_end_datetime := v_event_end_datetime + INTERVAL '1' DAY;
        END IF;
    
        -- Проверка продолжительности (1–3 часа)
        v_duration := v_event_end_datetime - v_event_datetime;
    
        IF v_duration < INTERVAL '1' HOUR OR 
           v_duration > INTERVAL '3' HOUR THEN
            RAISE_APPLICATION_ERROR(-20003, 'Продолжительность должна быть 1–3 часа');
        END IF;
    
        -- Проверка стоимости
        IF p_cost <= 0 OR p_cost >= 100 THEN
            RAISE_APPLICATION_ERROR(-20004, 'Стоимость должна быть больше 0 и меньше 100');
        END IF;
    
        -- Проверка количества участников
        IF p_people_count < 2 OR p_people_count > 50 THEN
            RAISE_APPLICATION_ERROR(-20005, 'Количество участников должно быть от 2 до 50');
        END IF;
    
        -- Создание объявления
        INSERT INTO VolleyHub_app.Adverts (
            Address, EventDate, StartTime, EndTime, GameLevel,
            Cost, PeopleCount, Description, UserId, Status
        ) VALUES (
            p_address, p_event_date, p_start_time, p_end_time, p_game_level,
            p_cost, p_people_count, p_description, p_user_id, 0
        ) RETURNING Id INTO p_advert_id;
    
    EXCEPTION
        WHEN OTHERS THEN
            RAISE;
    END CreateAdvert;
    
    PROCEDURE UpdateAdvert(
        p_advert_id     IN NUMBER,
        p_address       IN NVARCHAR2,
        p_event_date    IN DATE,
        p_start_time    IN TIMESTAMP,
        p_end_time      IN TIMESTAMP,
        p_game_level    IN NUMBER,
        p_cost          IN NUMBER,
        p_people_count  IN NUMBER,
        p_description   IN NCLOB,
        p_user_id       IN NUMBER
    )
    IS
        v_old_advert            AdvertRecord;
        v_participants_count    NUMBER;
        v_event_datetime        TIMESTAMP;
        v_event_end_datetime    TIMESTAMP;
        v_duration              INTERVAL DAY TO SECOND;
        v_now                   TIMESTAMP := SYSTIMESTAMP;
    BEGIN
        -- Получаем текущее объявление
        GetAdvertById(p_advert_id, v_old_advert);
    
        -- Проверка прав (создатель или админ)
        IF v_old_advert.UserId != p_user_id THEN
            DECLARE
                v_user_role NUMBER;
            BEGIN
                SELECT Role INTO v_user_role
                FROM VolleyHub_app.Users
                WHERE Id = p_user_id;
    
                IF v_user_role != 0 THEN -- 0 = admin
                    RAISE_APPLICATION_ERROR(-20006, 'Нет прав на редактирование этого объявления');
                END IF;
            EXCEPTION
                WHEN NO_DATA_FOUND THEN
                    RAISE_APPLICATION_ERROR(-20006, 'Нет прав на редактирование этого объявления');
            END;
        END IF;
    
        -- Формируем TIMESTAMP начала и конца события
        v_event_datetime := CAST(p_event_date AS TIMESTAMP)
                            + NUMTODSINTERVAL(EXTRACT(HOUR FROM p_start_time), 'HOUR')
                            + NUMTODSINTERVAL(EXTRACT(MINUTE FROM p_start_time), 'MINUTE')
                            + NUMTODSINTERVAL(EXTRACT(SECOND FROM p_start_time), 'SECOND');
    
        v_event_end_datetime := CAST(p_event_date AS TIMESTAMP)
                            + NUMTODSINTERVAL(EXTRACT(HOUR FROM p_end_time), 'HOUR')
                            + NUMTODSINTERVAL(EXTRACT(MINUTE FROM p_end_time), 'MINUTE')
                            + NUMTODSINTERVAL(EXTRACT(SECOND FROM p_end_time), 'SECOND');
    
        -- Если конец <= начало, значит переход через полночь
        IF v_event_end_datetime <= v_event_datetime THEN
            v_event_end_datetime := v_event_end_datetime + INTERVAL '1' DAY;
        END IF;
    
        -- Проверка: событие должно начинаться минимум через 2 часа
        IF v_event_datetime <= v_now + INTERVAL '2' HOUR THEN
            RAISE_APPLICATION_ERROR(-20002, 'Событие должно начинаться минимум через 2 часа');
        END IF;
    
        -- Проверка продолжительности (1–3 часа)
        v_duration := v_event_end_datetime - v_event_datetime;
        IF v_duration < INTERVAL '1' HOUR OR v_duration > INTERVAL '3' HOUR THEN
            RAISE_APPLICATION_ERROR(-20003, 'Продолжительность должна быть 1-3 часа');
        END IF;
    
        -- Проверка стоимости
        IF p_cost <= 0 OR p_cost >= 100 THEN
            RAISE_APPLICATION_ERROR(-20004, 'Стоимость должна быть больше 0 и меньше 100');
        END IF;
    
        -- Проверка количества участников
        SELECT COUNT(*) INTO v_participants_count
        FROM VolleyHub_app.AdvertParticipants
        WHERE AdvertId = p_advert_id AND JoinStatus = 1;
    
        IF p_people_count < v_participants_count THEN
            RAISE_APPLICATION_ERROR(-20007,
                'Невозможно указать меньшее количество участников, чем уже записано');
        END IF;
    
        IF p_people_count > 50 THEN
            RAISE_APPLICATION_ERROR(-20005, 'Максимум 50 участников');
        END IF;
    
        -- Обновление объявления
        UPDATE VolleyHub_app.Adverts
        SET Address      = p_address,
            EventDate    = p_event_date,
            StartTime    = p_start_time,
            EndTime      = p_end_time,
            GameLevel    = p_game_level,
            Cost         = p_cost,
            PeopleCount  = p_people_count,
            Description  = p_description
        WHERE Id = p_advert_id;
    
        -- Отправка уведомлений
        NotifyAdvertChanges(p_advert_id, v_old_advert);
    
    EXCEPTION
        WHEN OTHERS THEN
            RAISE;
    END UpdateAdvert;
        
    PROCEDURE DeleteAdvert(
        p_advert_id IN NUMBER,
        p_user_id IN NUMBER
    )
    IS
        v_advert AdvertRecord;
        v_address NVARCHAR2(400);
        v_creator_id NUMBER;
        v_event_datetime TIMESTAMP;
        v_now TIMESTAMP := SYSTIMESTAMP;
    BEGIN
        -- Получаем данные объявления
        BEGIN
            GetAdvertById(p_advert_id, v_advert);
        EXCEPTION
            WHEN NO_DATA_FOUND THEN
                RAISE_APPLICATION_ERROR(-20008, 'Объявление не найдено');
        END;
        
        -- Проверка прав (только создатель или админ)
        -- Упрощенная проверка
        IF v_advert.UserId != p_user_id THEN
            -- Проверяем, является ли пользователь админом
            DECLARE
                v_user_role NUMBER;
            BEGIN
                SELECT Role INTO v_user_role
                FROM VolleyHub_app.Users
                WHERE Id = p_user_id;
                
                IF v_user_role != 0 THEN -- 0 = admin
                    RAISE_APPLICATION_ERROR(-20006, 'Нет прав на удаление этого объявления');
                END IF;
            EXCEPTION
                WHEN NO_DATA_FOUND THEN
                    RAISE_APPLICATION_ERROR(-20006, 'Нет прав на удаление этого объявления');
            END;
        END IF;
        
        -- Проверка временных ограничений (минимум 2 часа до начала)
        v_event_datetime := v_advert.EventDate + (v_advert.StartTime - TRUNC(v_advert.StartTime));
        
        IF v_event_datetime <= v_now + INTERVAL '2' HOUR THEN
            RAISE_APPLICATION_ERROR(-20009, 
                'Удаление запрещено менее чем за 2 часа до начала игры');
        END IF;
        
        -- Сохраняем данные для уведомлений
        v_address := v_advert.Address;
        v_creator_id := v_advert.UserId;
        
        -- Создаем уведомления для участников и подписчиков
        FOR rec IN (
            SELECT DISTINCT UserId 
            FROM (
                SELECT UserId FROM VolleyHub_app.AdvertParticipants 
                WHERE AdvertId = p_advert_id AND JoinStatus = 1 AND UserId != v_creator_id
                UNION
                SELECT UserId FROM VolleyHub_app.AdvertSubscribers 
                WHERE AdvertId = p_advert_id AND UserId != v_creator_id
            )
        ) LOOP
            INSERT INTO VolleyHub_app.Notifications (
                UserId, Text, CreatedDate, IsRead, NotificationType
            ) VALUES (
                rec.UserId,
                'Объявление по адресу ' || v_address || ' было удалено',
                SYSTIMESTAMP, 0, 0
            );
        END LOOP;
        
        -- Обновляем существующие уведомления
        UPDATE VolleyHub_app.Notifications 
        SET RelatedAdvertId = NULL 
        WHERE RelatedAdvertId = p_advert_id;
        
        -- Удаляем участников
        DELETE FROM VolleyHub_app.AdvertParticipants WHERE AdvertId = p_advert_id;
        
        -- Удаляем подписчиков
        DELETE FROM VolleyHub_app.AdvertSubscribers WHERE AdvertId = p_advert_id;
        
        -- Удаляем объявление
        DELETE FROM VolleyHub_app.Adverts WHERE Id = p_advert_id;
        
    EXCEPTION
        WHEN OTHERS THEN
            RAISE;
    END DeleteAdvert;
    
    PROCEDURE GetAdvertById(
        p_advert_id IN NUMBER,
        p_advert OUT AdvertRecord
    )
    IS
    BEGIN
        SELECT 
            Id, Address, EventDate, StartTime, EndTime, GameLevel,
            Cost, PeopleCount, Description, UserId, CreatedDate,
            TwoHourNotificationSent, Status
        INTO p_advert
        FROM VolleyHub_app.Adverts
        WHERE Id = p_advert_id;
        
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RAISE_APPLICATION_ERROR(-20008, 'Объявление не найдено');
    END GetAdvertById;
    
    FUNCTION GetAdvertsByUser(
        p_user_id IN NUMBER
    ) RETURN AdvertTable PIPELINED
    IS
    BEGIN
        IF p_user_id IS NULL THEN
            -- Возвращаем все объявления
            FOR rec IN (
                SELECT 
                    Id, Address, EventDate, StartTime, EndTime, GameLevel,
                    Cost, PeopleCount, Description, UserId, CreatedDate,
                    TwoHourNotificationSent, Status
                FROM VolleyHub_app.Adverts
                ORDER BY EventDate, StartTime
            ) LOOP
                PIPE ROW(rec);
            END LOOP;
        ELSE
            -- Возвращаем объявления конкретного пользователя
            FOR rec IN (
                SELECT 
                    Id, Address, EventDate, StartTime, EndTime, GameLevel,
                    Cost, PeopleCount, Description, UserId, CreatedDate,
                    TwoHourNotificationSent, Status
                FROM VolleyHub_app.Adverts
                WHERE UserId = p_user_id
                ORDER BY EventDate, StartTime
            ) LOOP
                PIPE ROW(rec);
            END LOOP;
        END IF;
        
        RETURN;
    END GetAdvertsByUser;
    
    FUNCTION SearchAdverts(
        p_street IN NVARCHAR2 DEFAULT NULL,
        p_search_date IN DATE DEFAULT NULL,
        p_start_time IN TIMESTAMP DEFAULT NULL,
        p_end_time IN TIMESTAMP DEFAULT NULL,
        p_game_levels IN VARCHAR2 DEFAULT NULL,
        p_min_price IN NUMBER DEFAULT NULL,
        p_max_price IN NUMBER DEFAULT NULL
    ) RETURN AdvertTable PIPELINED
    IS
    BEGIN
        FOR rec IN (
            SELECT 
                Id, Address, EventDate, StartTime, EndTime, GameLevel,
                Cost, PeopleCount, Description, UserId, CreatedDate,
                TwoHourNotificationSent, Status
            FROM VolleyHub_app.Adverts
            WHERE Status = 0
              AND (p_street IS NULL OR Address LIKE '%' || p_street || '%')
              AND (p_search_date IS NULL OR TRUNC(EventDate) = TRUNC(p_search_date))
              AND (p_start_time IS NULL OR StartTime >= p_start_time)
              AND (p_end_time IS NULL OR EndTime <= p_end_time)
              AND (p_game_levels IS NULL OR 
                   ',' || p_game_levels || ',' LIKE '%,' || TO_CHAR(GameLevel) || ',%')
              AND (p_min_price IS NULL OR Cost >= p_min_price)
              AND (p_max_price IS NULL OR Cost <= p_max_price)
            ORDER BY EventDate, StartTime
        ) LOOP
            PIPE ROW(rec);
        END LOOP;
        
        RETURN;
    END SearchAdverts;
    
    FUNCTION GetParticipantsCount(
        p_advert_id IN NUMBER
    ) RETURN NUMBER
    IS
        v_count NUMBER;
    BEGIN
        SELECT COUNT(*) INTO v_count
        FROM VolleyHub_app.AdvertParticipants
        WHERE AdvertId = p_advert_id AND JoinStatus = 1;
        
        RETURN v_count;
    END GetParticipantsCount;
    
    PROCEDURE GetAdvertParticipants(
        p_advert_id IN NUMBER,
        p_participants OUT SYS_REFCURSOR
    )
    IS
    BEGIN
        OPEN p_participants FOR
        SELECT 
            Id, AdvertId, UserId, JoinStatus, JoinedDate
        FROM VolleyHub_app.AdvertParticipants
        WHERE AdvertId = p_advert_id
        ORDER BY JoinedDate;
    END GetAdvertParticipants;
    
    PROCEDURE GetAdvertSubscribers(
        p_advert_id IN NUMBER,
        p_subscribers OUT SYS_REFCURSOR
    )
    IS
    BEGIN
        OPEN p_subscribers FOR
        SELECT asub.*, u.Name, u.Email
        FROM VolleyHub_app.AdvertSubscribers asub
        JOIN VolleyHub_app.Users u ON asub.UserId = u.Id
        WHERE asub.AdvertId = p_advert_id
        ORDER BY asub.SubscribedDate;
    END GetAdvertSubscribers;
    
    -- Вспомогательная процедура для уведомлений об изменениях
    PROCEDURE NotifyAdvertChanges(
        p_advert_id IN NUMBER,
        p_old_advert IN AdvertRecord
    )
    IS
        v_new_advert AdvertRecord;
        v_changes CLOB;
    BEGIN
        -- Получаем обновленное объявление
        GetAdvertById(p_advert_id, v_new_advert);
        
        -- Формируем список изменений
        v_changes := 'В объявлении произошли изменения:' || CHR(10) || CHR(10);
        
        IF p_old_advert.Address != v_new_advert.Address THEN
            v_changes := v_changes || '📍 Адрес: ' || p_old_advert.Address || 
                        ' → ' || v_new_advert.Address || CHR(10);
        END IF;
        
        IF p_old_advert.EventDate != v_new_advert.EventDate THEN
            v_changes := v_changes || '📅 Дата: ' || 
                        TO_CHAR(p_old_advert.EventDate, 'DD.MM.YYYY') || 
                        ' → ' || TO_CHAR(v_new_advert.EventDate, 'DD.MM.YYYY') || CHR(10);
        END IF;
        
        -- Проверяем изменения времени
        IF p_old_advert.StartTime != v_new_advert.StartTime OR
           p_old_advert.EndTime != v_new_advert.EndTime THEN
            v_changes := v_changes || '⏱ Время: ' || 
                        TO_CHAR(p_old_advert.StartTime, 'HH24:MI') || '-' ||
                        TO_CHAR(p_old_advert.EndTime, 'HH24:MI') || 
                        ' → ' || TO_CHAR(v_new_advert.StartTime, 'HH24:MI') || '-' ||
                        TO_CHAR(v_new_advert.EndTime, 'HH24:MI') || CHR(10);
        END IF;
        
        IF p_old_advert.GameLevel != v_new_advert.GameLevel THEN
            v_changes := v_changes || '🏐 Уровень: ' || p_old_advert.GameLevel || 
                        ' → ' || v_new_advert.GameLevel || CHR(10);
        END IF;
        
        IF p_old_advert.Cost != v_new_advert.Cost THEN
            v_changes := v_changes || '💵 Стоимость: ' || p_old_advert.Cost || 
                        ' → ' || v_new_advert.Cost || CHR(10);
        END IF;
        
        IF p_old_advert.PeopleCount != v_new_advert.PeopleCount THEN
            v_changes := v_changes || '👥 Участники: ' || p_old_advert.PeopleCount || 
                        ' → ' || v_new_advert.PeopleCount || CHR(10);
        END IF;
        
        v_changes := v_changes || CHR(10) || 'Ссылка: [Объявление по адресу ' || 
                    v_new_advert.Address || ']';
        
        -- Отправляем уведомления участникам и подписчикам
        FOR rec IN (
            SELECT DISTINCT UserId 
            FROM (
                SELECT UserId FROM VolleyHub_app.AdvertParticipants 
                WHERE AdvertId = p_advert_id AND JoinStatus = 1 AND UserId != v_new_advert.UserId
                UNION
                SELECT UserId FROM VolleyHub_app.AdvertSubscribers 
                WHERE AdvertId = p_advert_id AND UserId != v_new_advert.UserId
            )
        ) LOOP
            INSERT INTO VolleyHub_app.Notifications (
                UserId, Text, CreatedDate, IsRead, NotificationType, RelatedAdvertId
            ) VALUES (
                rec.UserId,
                v_changes,
                SYSTIMESTAMP, 0, 1, p_advert_id
            );
        END LOOP;
        
    END NotifyAdvertChanges;
    
END AdvertOperations;
/

-- =============================================
-- 5. ПАКЕТ ДЛЯ УЧАСТИЯ В ОБЪЯВЛЕНИЯХ (ParticipationOperations)
-- =============================================

CREATE OR REPLACE PACKAGE VolleyHub_app.ParticipationOperations AS
    
    -- Запись на участие в объявлении
    PROCEDURE JoinAdvert(
        p_advert_id IN NUMBER,
        p_user_id IN NUMBER
    );
    
    -- Отмена участия
    PROCEDURE LeaveAdvert(
        p_advert_id IN NUMBER,
        p_user_id IN NUMBER
    );
    
    -- Подписка на объявление
    PROCEDURE SubscribeToAdvert(
        p_advert_id IN NUMBER,
        p_user_id IN NUMBER
    );
    
    -- Отписка от объявления
    PROCEDURE UnsubscribeFromAdvert(
        p_advert_id IN NUMBER,
        p_user_id IN NUMBER
    );
    
    -- Проверка участия пользователя
    FUNCTION IsUserParticipant(
        p_advert_id IN NUMBER,
        p_user_id IN NUMBER
    ) RETURN BOOLEAN;
    
    -- Проверка подписки пользователя
    FUNCTION IsUserSubscribed(
        p_advert_id IN NUMBER,
        p_user_id IN NUMBER
    ) RETURN BOOLEAN;
    
    -- Получение количества свободных мест
    FUNCTION GetAvailableSlots(
        p_advert_id IN NUMBER
    ) RETURN NUMBER;
    
    -- Уведомление подписчиков о свободных местах
    PROCEDURE NotifySubscribersAboutSlots(
        p_advert_id IN NUMBER
    );
    
    -- Получение участников по userId
    PROCEDURE GetParticipantsByUserId(
        p_user_id IN NUMBER,
        p_participants OUT SYS_REFCURSOR
    );
    
END ParticipationOperations;
/

CREATE OR REPLACE PACKAGE BODY VolleyHub_app.ParticipationOperations AS
    
    PROCEDURE JoinAdvert(
        p_advert_id IN NUMBER,
        p_user_id IN NUMBER
    )
    IS
        v_address NVARCHAR2(400);
        v_event_date DATE;
        v_start_time TIMESTAMP;
        v_people_count NUMBER;
        v_user_id_creator NUMBER;
        v_participants_count NUMBER;
        v_is_already_participant BOOLEAN;
        v_is_creator BOOLEAN;
        v_event_datetime TIMESTAMP;
        v_now TIMESTAMP := SYSTIMESTAMP;
    BEGIN
        -- Получаем данные объявления
        SELECT 
            Address, EventDate, StartTime, PeopleCount, UserId
        INTO 
            v_address, v_event_date, v_start_time, v_people_count, v_user_id_creator
        FROM VolleyHub_app.Adverts
        WHERE Id = p_advert_id;
        
        -- Проверяем, является ли пользователь создателем
        v_is_creator := v_user_id_creator = p_user_id;
        
        -- Проверка временных ограничений (нельзя записываться за 2 часа до начала)
        v_event_datetime := v_event_date + (v_start_time - TRUNC(v_start_time));
        
        IF v_event_datetime <= v_now + INTERVAL '2' HOUR THEN
            RAISE_APPLICATION_ERROR(-20010, 
                'Запись на участие запрещена менее чем за 2 часа до начала игры');
        END IF;
        
        -- Проверяем, не участвует ли уже пользователь
        v_is_already_participant := IsUserParticipant(p_advert_id, p_user_id);
        
        IF v_is_already_participant THEN
            RAISE_APPLICATION_ERROR(-20011, 'Вы уже участвуете в этом объявлении');
        END IF;
        
        -- Проверяем количество участников
        SELECT COUNT(*) INTO v_participants_count
        FROM VolleyHub_app.AdvertParticipants
        WHERE AdvertId = p_advert_id AND JoinStatus = 1;
        
        IF v_participants_count >= v_people_count THEN
            RAISE_APPLICATION_ERROR(-20012, 'Все места заняты');
        END IF;
        
        -- Добавляем участника (создатель тоже может записаться)
        INSERT INTO VolleyHub_app.AdvertParticipants (
            AdvertId, UserId, JoinStatus
        ) VALUES (
            p_advert_id, p_user_id, 1
        );
        
        -- Если пользователь был подписчиком, удаляем подписку
        DELETE FROM VolleyHub_app.AdvertSubscribers
        WHERE AdvertId = p_advert_id AND UserId = p_user_id;
        
        -- Обязательно коммитим изменения
        COMMIT;
        
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RAISE_APPLICATION_ERROR(-20008, 'Объявление не найдено');
        WHEN OTHERS THEN
            RAISE;
    END JoinAdvert;
    
    PROCEDURE LeaveAdvert(
        p_advert_id IN NUMBER,
        p_user_id IN NUMBER
    )
    IS
        v_is_participant BOOLEAN;
        v_event_datetime TIMESTAMP;
        v_address NVARCHAR2(400);
        v_event_date DATE;
        v_start_time TIMESTAMP;
        v_now TIMESTAMP := SYSTIMESTAMP;
    BEGIN
        -- Получаем данные объявления
        SELECT Address, EventDate, StartTime
        INTO v_address, v_event_date, v_start_time
        FROM VolleyHub_app.Adverts
        WHERE Id = p_advert_id;
        
        -- Проверка временных ограничений (можно отписаться не позже чем за 1 час до начала)
        v_event_datetime := v_event_date + (v_start_time - TRUNC(v_start_time));
        
        IF v_event_datetime <= v_now + INTERVAL '1' HOUR THEN
            RAISE_APPLICATION_ERROR(-20013, 
                'Отписка запрещена менее чем за 1 час до начала игры');
        END IF;
        
        -- Проверяем, участвует ли пользователь
        v_is_participant := IsUserParticipant(p_advert_id, p_user_id);
        
        IF NOT v_is_participant THEN
            RAISE_APPLICATION_ERROR(-20014, 'Вы не участвуете в этом объявлении');
        END IF;
        
        -- Удаляем участника (создатель тоже может отписаться)
        DELETE FROM VolleyHub_app.AdvertParticipants
        WHERE AdvertId = p_advert_id AND UserId = p_user_id;
        
        -- Обязательно коммитим удаление участника
        COMMIT;
        
        -- Проверяем и уведомляем подписчиков о свободных местах
        NotifySubscribersAboutSlots(p_advert_id);
        
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RAISE_APPLICATION_ERROR(-20008, 'Объявление не найдено');
        WHEN OTHERS THEN
            RAISE;
    END LeaveAdvert;
    
    PROCEDURE SubscribeToAdvert(
        p_advert_id IN NUMBER,
        p_user_id IN NUMBER
    )
    IS
        v_address NVARCHAR2(400);
        v_people_count NUMBER;
        v_is_participant BOOLEAN;
        v_is_subscribed BOOLEAN;
        v_participants_count NUMBER;
        v_event_date DATE;
        v_start_time TIMESTAMP;
    BEGIN
        -- Получаем данные объявления
        SELECT Address, PeopleCount, EventDate, StartTime
        INTO v_address, v_people_count, v_event_date, v_start_time
        FROM VolleyHub_app.Adverts
        WHERE Id = p_advert_id;
        
        -- Проверяем, не участвует ли уже пользователь
        v_is_participant := IsUserParticipant(p_advert_id, p_user_id);
        
        IF v_is_participant THEN
            RAISE_APPLICATION_ERROR(-20015, 'Вы уже участвуете в этом объявлении');
        END IF;
        
        -- Проверяем, не подписан ли уже пользователь
        v_is_subscribed := IsUserSubscribed(p_advert_id, p_user_id);
        
        IF v_is_subscribed THEN
            RAISE_APPLICATION_ERROR(-20016, 'Вы уже подписаны на это объявление');
        END IF;
        
        -- Проверяем, есть ли свободные места (подписываться можно только если мест нет)
        SELECT COUNT(*) INTO v_participants_count
        FROM VolleyHub_app.AdvertParticipants
        WHERE AdvertId = p_advert_id AND JoinStatus = 1;
        
        IF v_participants_count < v_people_count THEN
            RAISE_APPLICATION_ERROR(-20017, 'На это объявление еще есть свободные места');
        END IF;
        
        -- Проверяем, что событие еще не началось
        IF v_event_date + (v_start_time - TRUNC(v_start_time)) <= SYSTIMESTAMP THEN
            RAISE_APPLICATION_ERROR(-20025, 'Нельзя подписаться на уже начавшееся событие');
        END IF;
        
        -- Добавляем подписчика
        INSERT INTO VolleyHub_app.AdvertSubscribers (
            AdvertId, UserId
        ) VALUES (
            p_advert_id, p_user_id
        );
        
        COMMIT;
        
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RAISE_APPLICATION_ERROR(-20008, 'Объявление не найдено');
        WHEN OTHERS THEN
            RAISE;
    END SubscribeToAdvert;
    
    PROCEDURE UnsubscribeFromAdvert(
        p_advert_id IN NUMBER,
        p_user_id IN NUMBER
    )
    IS
        v_is_subscribed BOOLEAN;
    BEGIN
        -- Проверяем, подписан ли пользователь
        v_is_subscribed := IsUserSubscribed(p_advert_id, p_user_id);
        
        IF NOT v_is_subscribed THEN
            RAISE_APPLICATION_ERROR(-20018, 'Вы не подписаны на это объявление');
        END IF;
        
        -- Удаляем подписку
        DELETE FROM VolleyHub_app.AdvertSubscribers
        WHERE AdvertId = p_advert_id AND UserId = p_user_id;
        
        COMMIT;
        
    EXCEPTION
        WHEN OTHERS THEN
            RAISE;
    END UnsubscribeFromAdvert;
    
    FUNCTION IsUserParticipant(
        p_advert_id IN NUMBER,
        p_user_id IN NUMBER
    ) RETURN BOOLEAN
    IS
        v_count NUMBER;
    BEGIN
        SELECT COUNT(*) INTO v_count
        FROM VolleyHub_app.AdvertParticipants
        WHERE AdvertId = p_advert_id 
          AND UserId = p_user_id 
          AND JoinStatus = 1;
        
        RETURN v_count > 0;
    END IsUserParticipant;
    
    FUNCTION IsUserSubscribed(
        p_advert_id IN NUMBER,
        p_user_id IN NUMBER
    ) RETURN BOOLEAN
    IS
        v_count NUMBER;
    BEGIN
        SELECT COUNT(*) INTO v_count
        FROM VolleyHub_app.AdvertSubscribers
        WHERE AdvertId = p_advert_id AND UserId = p_user_id;
        
        RETURN v_count > 0;
    END IsUserSubscribed;
    
    FUNCTION GetAvailableSlots(
        p_advert_id IN NUMBER
    ) RETURN NUMBER
    IS
        v_people_count NUMBER;
        v_participants_count NUMBER;
    BEGIN
        -- Получаем количество участников из объявления
        SELECT PeopleCount INTO v_people_count
        FROM VolleyHub_app.Adverts
        WHERE Id = p_advert_id;
        
        -- Получаем количество участников
        SELECT COUNT(*) INTO v_participants_count
        FROM VolleyHub_app.AdvertParticipants
        WHERE AdvertId = p_advert_id AND JoinStatus = 1;
        
        RETURN v_people_count - v_participants_count;
        
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RETURN 0;
        WHEN OTHERS THEN
            RETURN 0;
    END GetAvailableSlots;
    
    PROCEDURE NotifySubscribersAboutSlots(
        p_advert_id IN NUMBER
    )
    IS
        v_address NVARCHAR2(400);
        v_event_date DATE;
        v_start_time TIMESTAMP;
        v_people_count NUMBER;
        v_participants_count NUMBER;
        v_available_slots NUMBER;
        v_first_subscriber_id NUMBER;
        v_first_subscriber_name NVARCHAR2(200);
        v_notification_text NVARCHAR2(1000);
        v_minsk_time TIMESTAMP;
    BEGIN
        -- Получаем данные объявления
        BEGIN
            SELECT 
                Address, 
                EventDate, 
                StartTime,
                PeopleCount
            INTO 
                v_address, 
                v_event_date, 
                v_start_time,
                v_people_count
            FROM VolleyHub_app.Adverts
            WHERE Id = p_advert_id;
            
        EXCEPTION
            WHEN NO_DATA_FOUND THEN
                RETURN; -- Объявление не найдено
        END;
        
        -- Получаем количество участников
        SELECT COUNT(*) INTO v_participants_count
        FROM VolleyHub_app.AdvertParticipants
        WHERE AdvertId = p_advert_id AND JoinStatus = 1;
        
        -- Рассчитываем количество свободных мест
        v_available_slots := v_people_count - v_participants_count;
        
        -- Если есть свободные места
        IF v_available_slots > 0 THEN
            -- Получаем первого подписчика
            BEGIN
                SELECT 
                    asub.UserId,
                    u.Name
                INTO 
                    v_first_subscriber_id,
                    v_first_subscriber_name
                FROM VolleyHub_app.AdvertSubscribers asub
                JOIN VolleyHub_app.Users u ON asub.UserId = u.Id
                WHERE asub.AdvertId = p_advert_id
                ORDER BY asub.SubscribedDate
                FETCH FIRST 1 ROW ONLY;
                
            EXCEPTION
                WHEN NO_DATA_FOUND THEN
                    RETURN; -- Нет подписчиков
            END;
            
            -- Формируем текст уведомления
            v_notification_text := '🎉 Освободилось место!' || CHR(10) ||
                                 '📍 Адрес: ' || v_address || CHR(10) ||
                                 '📅 Дата: ' || TO_CHAR(v_event_date, 'DD.MM.YYYY') || CHR(10) ||
                                 '⏰ Время: ' || TO_CHAR(v_start_time, 'HH24:MI') || CHR(10) ||
                                 '👥 Свободных мест: ' || v_available_slots || CHR(10) ||
                                 CHR(10) ||
                                 'Успейте записаться первым!';
            
            -- Получаем текущее время в Минске
            SELECT FROM_TZ(CAST(SYSDATE AS TIMESTAMP), 'UTC') AT TIME ZONE 'Europe/Minsk' 
            INTO v_minsk_time
            FROM DUAL;
            
            -- Создаем уведомление для подписчика
            INSERT INTO VolleyHub_app.Notifications (
                UserId, 
                Text, 
                CreatedDate, 
                IsRead, 
                NotificationType, 
                RelatedAdvertId
            ) VALUES (
                v_first_subscriber_id,
                v_notification_text,
                v_minsk_time,
                0, 
                1, -- advert notification type
                p_advert_id
            );
            
            -- Удаляем этого подписчика
            DELETE FROM VolleyHub_app.AdvertSubscribers
            WHERE AdvertId = p_advert_id AND UserId = v_first_subscriber_id;
            
            COMMIT;
            
        END IF;
        
    EXCEPTION
        WHEN OTHERS THEN
            NULL; -- Логируем ошибку без отправки уведомлений
    END NotifySubscribersAboutSlots;
    
    -- Получение участников по userId
    PROCEDURE GetParticipantsByUserId(
        p_user_id IN NUMBER,
        p_participants OUT SYS_REFCURSOR
    )
    IS
    BEGIN
        OPEN p_participants FOR
        SELECT 
            Id, AdvertId, UserId, JoinStatus, JoinedDate
        FROM VolleyHub_app.AdvertParticipants 
        WHERE UserId = p_user_id AND JoinStatus = 1
        ORDER BY JoinedDate DESC;
    END GetParticipantsByUserId;
    
END ParticipationOperations;
/

-- =============================================
-- 6. ПАКЕТ ДЛЯ УВЕДОМЛЕНИЙ (NotificationOperations)
-- =============================================

CREATE OR REPLACE PACKAGE VolleyHub_app.NotificationOperations AS
    
    -- Создание уведомления
    PROCEDURE CreateNotification(
        p_user_id IN NUMBER,
        p_text IN NVARCHAR2,
        p_notification_type IN NUMBER DEFAULT 0,
        p_related_advert_id IN NUMBER DEFAULT NULL
    );
    
    -- Получение уведомлений пользователя
    PROCEDURE GetUserNotifications(
        p_user_id IN NUMBER,
        p_notifications OUT SYS_REFCURSOR
    );
    
    -- Получение ВСЕХ уведомлений (для админов)
    PROCEDURE GetAllNotifications(
        p_admin_user_id IN NUMBER,
        p_notifications OUT SYS_REFCURSOR
    );
    
    -- Получение уведомления по ID
    PROCEDURE GetNotificationById(
        p_notification_id IN NUMBER,
        p_user_id IN NUMBER,
        p_notification OUT SYS_REFCURSOR
    );
    
    -- Обновление уведомления
    PROCEDURE UpdateNotification(
        p_notification_id IN NUMBER,
        p_user_id IN NUMBER,
        p_text IN NVARCHAR2,
        p_is_read IN NUMBER,
        p_notification_type IN NUMBER,
        p_related_advert_id IN NUMBER DEFAULT NULL
    );
    
    -- Отметить уведомление как прочитанное
    PROCEDURE MarkAsRead(
        p_notification_id IN NUMBER,
        p_user_id IN NUMBER
    );
    
    -- Удаление уведомления
    PROCEDURE DeleteNotification(
        p_notification_id IN NUMBER,
        p_user_id IN NUMBER
    );
    
    -- Отправка системных уведомлений
    PROCEDURE SendSystemNotification(
        p_user_id IN NUMBER,
        p_text IN NVARCHAR2
    );
    
    -- Проверка и отправка уведомлений за 2 часа до начала
    PROCEDURE CheckAndSendReminderNotifications;
    
END NotificationOperations;
/

CREATE OR REPLACE PACKAGE BODY VolleyHub_app.NotificationOperations AS
    
    PROCEDURE CreateNotification(
        p_user_id IN NUMBER,
        p_text IN NVARCHAR2,
        p_notification_type IN NUMBER DEFAULT 0,
        p_related_advert_id IN NUMBER DEFAULT NULL
    )
    IS
        v_minsk_time TIMESTAMP;
    BEGIN
        -- Получаем текущее время в Минске
        SELECT FROM_TZ(CAST(SYSDATE AS TIMESTAMP), 'UTC') AT TIME ZONE 'Europe/Minsk' 
        INTO v_minsk_time
        FROM DUAL;
        
        INSERT INTO VolleyHub_app.Notifications (
            UserId, Text, CreatedDate, IsRead, NotificationType, RelatedAdvertId
        ) VALUES (
            p_user_id, 
            p_text, 
            v_minsk_time,
            0, 
            p_notification_type, 
            p_related_advert_id
        );
    END CreateNotification;
    
    PROCEDURE GetUserNotifications(
        p_user_id IN NUMBER,
        p_notifications OUT SYS_REFCURSOR
    )
    IS
    BEGIN
        OPEN p_notifications FOR
        SELECT 
            n.Id,
            n.Text,
            n.CreatedDate,
            n.UserId,
            n.IsRead,
            n.NotificationType,
            n.RelatedAdvertId,
            a.Address as AdvertAddress,
            a.EventDate as AdvertDate,
            a.StartTime as AdvertStartTime
        FROM VolleyHub_app.Notifications n
        LEFT JOIN VolleyHub_app.Adverts a ON n.RelatedAdvertId = a.Id
        WHERE n.UserId = p_user_id
        ORDER BY n.CreatedDate DESC;
    END GetUserNotifications;
    
    PROCEDURE GetAllNotifications(
        p_admin_user_id IN NUMBER,
        p_notifications OUT SYS_REFCURSOR
    )
    IS
        v_is_admin NUMBER;
    BEGIN
        -- Проверяем права администратора
        SELECT COUNT(*) INTO v_is_admin
        FROM VolleyHub_app.Users
        WHERE Id = p_admin_user_id AND Role = 0;
        
        IF v_is_admin = 0 THEN
            RAISE_APPLICATION_ERROR(-20024, 'Только администратор может просматривать все уведомления');
        END IF;
        
        OPEN p_notifications FOR
        SELECT 
            n.Id,
            n.Text,
            n.CreatedDate,
            n.UserId,
            n.IsRead,
            n.NotificationType,
            n.RelatedAdvertId,
            a.Address as AdvertAddress,
            a.EventDate as AdvertDate,
            a.StartTime as AdvertStartTime,
            u.Name as UserName,
            u.Email as UserEmail
        FROM VolleyHub_app.Notifications n
        LEFT JOIN VolleyHub_app.Adverts a ON n.RelatedAdvertId = a.Id
        LEFT JOIN VolleyHub_app.Users u ON n.UserId = u.Id
        ORDER BY n.CreatedDate DESC;
    END GetAllNotifications;
    
    PROCEDURE GetNotificationById(
        p_notification_id IN NUMBER,
        p_user_id IN NUMBER,
        p_notification OUT SYS_REFCURSOR
    )
    IS
        v_is_admin NUMBER;
        v_notification_user_id NUMBER;
    BEGIN
        -- Проверяем, является ли пользователь админом
        SELECT COUNT(*) INTO v_is_admin
        FROM VolleyHub_app.Users
        WHERE Id = p_user_id AND Role = 0;
        
        -- Получаем владельца уведомления
        BEGIN
            SELECT UserId INTO v_notification_user_id
            FROM VolleyHub_app.Notifications
            WHERE Id = p_notification_id;
        EXCEPTION
            WHEN NO_DATA_FOUND THEN
                RAISE_APPLICATION_ERROR(-20020, 'Уведомление не найдено');
        END;
        
        -- Проверяем права доступа (только владелец или админ)
        IF v_notification_user_id != p_user_id AND v_is_admin = 0 THEN
            RAISE_APPLICATION_ERROR(-20019, 'Нет прав на просмотр этого уведомления');
        END IF;
        
        OPEN p_notification FOR
        SELECT 
            n.Id,
            n.Text,
            n.CreatedDate,
            n.UserId,
            n.IsRead,
            n.NotificationType,
            n.RelatedAdvertId,
            a.Address as AdvertAddress,
            a.EventDate as AdvertDate,
            a.StartTime as AdvertStartTime
        FROM VolleyHub_app.Notifications n
        LEFT JOIN VolleyHub_app.Adverts a ON n.RelatedAdvertId = a.Id
        WHERE n.Id = p_notification_id;
    END GetNotificationById;
    
    PROCEDURE UpdateNotification(
        p_notification_id IN NUMBER,
        p_user_id IN NUMBER,
        p_text IN NVARCHAR2,
        p_is_read IN NUMBER,
        p_notification_type IN NUMBER,
        p_related_advert_id IN NUMBER DEFAULT NULL
    )
    IS
        v_notification_user_id NUMBER;
    BEGIN
        -- Получаем владельца уведомления
        SELECT UserId INTO v_notification_user_id
        FROM VolleyHub_app.Notifications
        WHERE Id = p_notification_id;
        
        -- Проверяем права (только владелец может изменять)
        IF v_notification_user_id != p_user_id THEN
            RAISE_APPLICATION_ERROR(-20019, 'Нет прав на изменение этого уведомления');
        END IF;
        
        UPDATE VolleyHub_app.Notifications
        SET Text = p_text,
            IsRead = p_is_read,
            NotificationType = p_notification_type,
            RelatedAdvertId = p_related_advert_id
        WHERE Id = p_notification_id;
        
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RAISE_APPLICATION_ERROR(-20020, 'Уведомление не найдено');
    END UpdateNotification;
    
    PROCEDURE MarkAsRead(
        p_notification_id IN NUMBER,
        p_user_id IN NUMBER
    )
    IS
        v_notification_user_id NUMBER;
    BEGIN
        -- Получаем владельца уведомления
        SELECT UserId INTO v_notification_user_id
        FROM VolleyHub_app.Notifications
        WHERE Id = p_notification_id;
        
        IF v_notification_user_id != p_user_id THEN
            RAISE_APPLICATION_ERROR(-20019, 'Нет прав на изменение этого уведомления');
        END IF;
        
        UPDATE VolleyHub_app.Notifications
        SET IsRead = 1
        WHERE Id = p_notification_id;
        
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RAISE_APPLICATION_ERROR(-20020, 'Уведомление не найдено');
    END MarkAsRead;
    
    PROCEDURE DeleteNotification(
        p_notification_id IN NUMBER,
        p_user_id IN NUMBER
    )
    IS
        v_notification_user_id NUMBER;
        v_error_message NVARCHAR2(4000);
    BEGIN
        -- Проверяем существование уведомления
        BEGIN
            SELECT UserId INTO v_notification_user_id
            FROM VolleyHub_app.Notifications
            WHERE Id = p_notification_id;
            
        EXCEPTION
            WHEN NO_DATA_FOUND THEN
                RAISE_APPLICATION_ERROR(-20020, 'Уведомление не найдено');
        END;
        
        -- Проверяем права (только владелец уведомления может его удалить)
        IF v_notification_user_id != p_user_id THEN
            RAISE_APPLICATION_ERROR(-20019, 'Нет прав на удаление этого уведомления');
        END IF;
        
        -- Удаляем уведомление
        DELETE FROM VolleyHub_app.Notifications
        WHERE Id = p_notification_id;
        
    EXCEPTION
        WHEN OTHERS THEN
            RAISE;
    END DeleteNotification;
    
    PROCEDURE SendSystemNotification(
        p_user_id IN NUMBER,
        p_text IN NVARCHAR2
    )
    IS
    BEGIN
        CreateNotification(p_user_id, p_text, 0, NULL);
    END SendSystemNotification;
    
    PROCEDURE CheckAndSendReminderNotifications
    IS
        v_current_time TIMESTAMP;
        v_event_datetime TIMESTAMP;
        v_time_diff_minutes NUMBER;
        v_total_participants_count NUMBER;    -- ВСЕ участники (включая создателя, если он записался)
        v_other_participants_count NUMBER;    -- Участники кроме создателя
        v_notification_text NVARCHAR2(1000);
        v_address NVARCHAR2(400);
        v_event_date DATE;
        v_start_time TIMESTAMP;
        v_creator_id NUMBER;
        v_notification_exists NUMBER;
        v_is_creator_participant NUMBER;      -- Флаг: записался ли создатель как участник (0 или 1)
    BEGIN
        -- Получаем текущее время в Минске
        SELECT FROM_TZ(CAST(SYSDATE AS TIMESTAMP), 'UTC') AT TIME ZONE 'Europe/Minsk' 
        INTO v_current_time
        FROM DUAL;
        
        -- Проверяем все активные объявления, до начала которых менее 2 часов
        FOR advert_rec IN (
            SELECT 
                a.Id,
                a.Address,
                a.EventDate,
                a.StartTime,
                a.UserId as CreatorId
            FROM VolleyHub_app.Adverts a
            WHERE a.Status = 0 -- только активные
              AND a.EventDate >= TRUNC(SYSDATE) - 1
              AND a.EventDate <= TRUNC(SYSDATE) + 1 -- +1 день вперед
        ) LOOP
            BEGIN
                -- Сохраняем данные для уведомлений
                v_address := advert_rec.Address;
                v_event_date := advert_rec.EventDate;
                v_start_time := advert_rec.StartTime;
                v_creator_id := advert_rec.CreatorId;
                
                -- Рассчитываем время события
                v_event_datetime := TO_TIMESTAMP(
                    TO_CHAR(v_event_date, 'YYYY-MM-DD') || ' ' || 
                    TO_CHAR(v_start_time, 'HH24:MI:SS'),
                    'YYYY-MM-DD HH24:MI:SS'
                );
                
                -- Рассчитываем разницу во времени (минуты до начала)
                SELECT 
                    ROUND(
                        EXTRACT(DAY FROM (v_event_datetime - v_current_time)) * 24 * 60 +
                        EXTRACT(HOUR FROM (v_event_datetime - v_current_time)) * 60 +
                        EXTRACT(MINUTE FROM (v_event_datetime - v_current_time))
                    )
                INTO v_time_diff_minutes
                FROM DUAL;
                
                -- Если до начала от 0 до 120 минут
                IF v_time_diff_minutes >= 0 AND v_time_diff_minutes <= 120 THEN
                    
                    -- Проверяем, отправлялось ли уже уведомление об этом объявлении в последние 10 минут
                    SELECT COUNT(*)
                    INTO v_notification_exists
                    FROM VolleyHub_app.Notifications
                    WHERE RelatedAdvertId = advert_rec.Id
                      AND NotificationType = 2 -- тип "напоминание"
                      AND CreatedDate >= v_current_time - INTERVAL '10' MINUTE;
                    
                    -- Если уведомление не отправлялось в последние 10 минут, отправляем
                    IF v_notification_exists = 0 THEN
                        
                        -- Получаем ОБЩЕЕ количество участников (включая создателя, если он записался)
                        SELECT COUNT(*) INTO v_total_participants_count
                        FROM VolleyHub_app.AdvertParticipants
                        WHERE AdvertId = advert_rec.Id 
                          AND JoinStatus = 1;
                        
                        -- Проверяем, записался ли создатель как участник (1 = да, 0 = нет)
                        SELECT COUNT(*) INTO v_is_creator_participant
                        FROM VolleyHub_app.AdvertParticipants
                        WHERE AdvertId = advert_rec.Id 
                          AND JoinStatus = 1
                          AND UserId = v_creator_id;
                        
                        -- Получаем количество других участников (кроме создателя)
                        SELECT COUNT(*) INTO v_other_participants_count
                        FROM VolleyHub_app.AdvertParticipants
                        WHERE AdvertId = advert_rec.Id 
                          AND JoinStatus = 1
                          AND UserId != v_creator_id;
                        
                        -- Формируем текст уведомления с оставшимся временем
                        IF v_time_diff_minutes = 0 THEN
                            v_notification_text := 'Игра начинается сейчас!';
                        ELSIF v_time_diff_minutes < 60 THEN
                            v_notification_text := 'Игра начнется через ' || v_time_diff_minutes || ' минут!';
                        ELSE
                            DECLARE
                                v_hours NUMBER := TRUNC(v_time_diff_minutes / 60);
                                v_minutes NUMBER := v_time_diff_minutes - (v_hours * 60);
                            BEGIN
                                IF v_minutes = 0 THEN
                                    v_notification_text := 'Игра начнется через ' || v_hours || ' часов!';
                                ELSE
                                    v_notification_text := 'Игра начнется через ' || v_hours || ' часов ' || v_minutes || ' минут!';
                                END IF;
                            END;
                        END IF;
                        
                        -- Добавляем детали (основной текст)
                        v_notification_text := v_notification_text || CHR(10) ||
                            '📍 Адрес: ' || v_address || CHR(10) ||
                            '📅 Дата: ' || TO_CHAR(v_event_date, 'DD.MM.YYYY') || CHR(10) ||
                            '⏰ Время: ' || TO_CHAR(v_start_time, 'HH24:MI');
                        
                        -- Уведомления другим участникам (кроме создателя)
                        IF v_other_participants_count > 0 THEN
                            FOR participant_rec IN (
                                SELECT DISTINCT UserId
                                FROM VolleyHub_app.AdvertParticipants
                                WHERE AdvertId = advert_rec.Id 
                                  AND JoinStatus = 1
                                  AND UserId != v_creator_id -- ИСКЛЮЧАЕМ СОЗДАТЕЛЯ
                            ) LOOP
                                INSERT INTO VolleyHub_app.Notifications (
                                    UserId, Text, CreatedDate, IsRead, 
                                    NotificationType, RelatedAdvertId
                                ) VALUES (
                                    participant_rec.UserId,
                                    v_notification_text, -- тот же текст для всех участников
                                    v_current_time,
                                    0, 
                                    2, -- тип: напоминание
                                    advert_rec.Id
                                );
                            END LOOP;
                        END IF;
                        
                        -- Уведомление создателю (с дополнительной информацией)
                        DECLARE
                            v_creator_notification_text NVARCHAR2(1000);
                        BEGIN
                            v_creator_notification_text := v_notification_text || CHR(10);
                            
                            IF v_total_participants_count > 0 THEN
                                IF v_is_creator_participant = 1 THEN -- Проверяем как NUMBER (1 = true)
                                    -- Если создатель тоже участник
                                    IF v_total_participants_count = 1 THEN
                                        v_creator_notification_text := v_creator_notification_text ||
                                            '👥 Вы единственный участник';
                                    ELSE
                                        v_creator_notification_text := v_creator_notification_text ||
                                            '👥 Всего участников: ' || v_total_participants_count || 
                                            ' (включая вас и ' || v_other_participants_count || ' других)';
                                    END IF;
                                ELSE
                                    -- Если создатель не участник
                                    v_creator_notification_text := v_creator_notification_text ||
                                        '👥 Участников: ' || v_total_participants_count;
                                END IF;
                            ELSE
                                v_creator_notification_text := v_creator_notification_text ||
                                    '👥 Пока нет участников';
                            END IF;
                            
                            INSERT INTO VolleyHub_app.Notifications (
                                UserId, Text, CreatedDate, IsRead, 
                                NotificationType, RelatedAdvertId
                            ) VALUES (
                                v_creator_id,
                                v_creator_notification_text,
                                v_current_time,
                                0, 
                                2,
                                advert_rec.Id
                            );
                        END;
                        
                    END IF; -- конец проверки на существование уведомления
                    
                END IF; -- конец проверки времени
                
            EXCEPTION
                WHEN OTHERS THEN
                    -- Продолжаем с другим объявлением при ошибке
                    NULL;
            END;
        END LOOP;
        
        COMMIT;
        
    EXCEPTION
        WHEN OTHERS THEN
            -- При глобальной ошибке просто откатываем
            ROLLBACK;
    END CheckAndSendReminderNotifications;
    
END NotificationOperations;
/

-- =============================================
-- 7. ПРОЦЕДУРЫ ДЛЯ РАБОТЫ С МАССИВАМИ
-- =============================================

CREATE OR REPLACE PACKAGE VolleyHub_app.NotificationBatchOperations AS
    
    -- Создание нескольких уведомлений
    PROCEDURE CreateNotificationsBatch(
        p_notifications_data IN SYS_REFCURSOR
    );
    
    -- Удаление нескольких уведомлений
    PROCEDURE DeleteNotificationsBatch(
        p_notification_ids IN VARCHAR2,
        p_user_id IN NUMBER
    );
    
    -- Отметить несколько уведомлений как прочитанные
    PROCEDURE MarkMultipleAsRead(
        p_notification_ids IN VARCHAR2,
        p_user_id IN NUMBER
    );
    
END NotificationBatchOperations;
/

CREATE OR REPLACE PACKAGE BODY VolleyHub_app.NotificationBatchOperations AS
    
    PROCEDURE CreateNotificationsBatch(
        p_notifications_data IN SYS_REFCURSOR
    )
    IS
        v_user_id NUMBER;
        v_text NVARCHAR2(1000);
        v_notification_type NUMBER;
        v_related_advert_id NUMBER;
        v_minsk_time TIMESTAMP;
    BEGIN
        -- Получаем текущее время в Минске
        SELECT FROM_TZ(CAST(SYSDATE AS TIMESTAMP), 'UTC') AT TIME ZONE 'Europe/Minsk' 
        INTO v_minsk_time
        FROM DUAL;
        
        -- Читаем данные из курсора
        LOOP
            FETCH p_notifications_data INTO v_user_id, v_text, v_notification_type, v_related_advert_id;
            EXIT WHEN p_notifications_data%NOTFOUND;
            
            INSERT INTO VolleyHub_app.Notifications (
                UserId, Text, CreatedDate, IsRead, NotificationType, RelatedAdvertId
            ) VALUES (
                v_user_id, 
                v_text, 
                v_minsk_time,
                0, 
                v_notification_type, 
                v_related_advert_id
            );
        END LOOP;
        
        CLOSE p_notifications_data;
    END CreateNotificationsBatch;
    
    PROCEDURE DeleteNotificationsBatch(
        p_notification_ids IN VARCHAR2,
        p_user_id IN NUMBER
    )
    IS
        v_sql VARCHAR2(4000);
    BEGIN
        v_sql := 'DELETE FROM VolleyHub_app.Notifications 
                  WHERE Id IN (' || p_notification_ids || ') 
                  AND UserId = :userId';
        
        EXECUTE IMMEDIATE v_sql USING p_user_id;
    END DeleteNotificationsBatch;
    
    PROCEDURE MarkMultipleAsRead(
        p_notification_ids IN VARCHAR2,
        p_user_id IN NUMBER
    )
    IS
        v_sql VARCHAR2(4000);
    BEGIN
        v_sql := 'UPDATE VolleyHub_app.Notifications 
                  SET IsRead = 1 
                  WHERE Id IN (' || p_notification_ids || ') 
                  AND UserId = :userId';
        
        EXECUTE IMMEDIATE v_sql USING p_user_id;
    END MarkMultipleAsRead;
    
END NotificationBatchOperations;
/

-- =============================================
-- 7.2 ПРОЦЕДУРЫ ДЛЯ РАБОТЫ С ПОЛЬЗОВАТЕЛЯМИ
-- =============================================

CREATE OR REPLACE PACKAGE VolleyHub_app.UserOperations AS
    
    -- Получение пользователя по ID
    PROCEDURE GET_USER_BY_ID(
        p_id IN NUMBER,
        p_cursor OUT SYS_REFCURSOR
    );
    
    -- Получение пользователя по email
    PROCEDURE GET_USER_BY_EMAIL(
        p_email IN NVARCHAR2,
        p_cursor OUT SYS_REFCURSOR
    );
    
    -- Получение всех пользователей
    PROCEDURE GET_ALL_USERS(
        p_cursor OUT SYS_REFCURSOR
    );
    
    -- Проверка существования пользователя
    FUNCTION USER_EXISTS(
        p_id IN NUMBER
    ) RETURN NUMBER;
    
END UserOperations;
/

CREATE OR REPLACE PACKAGE BODY VolleyHub_app.UserOperations AS
    
    PROCEDURE GET_USER_BY_ID(
        p_id IN NUMBER,
        p_cursor OUT SYS_REFCURSOR
    )
    IS
    BEGIN
        OPEN p_cursor FOR
        SELECT 
            Id, Name, Email, Phone, GameLevel, Password,
            Language, Theme, IsBlocked, CreatedDate, Role
        FROM VolleyHub_app.Users
        WHERE Id = p_id;
    END GET_USER_BY_ID;
    
    PROCEDURE GET_USER_BY_EMAIL(
        p_email IN NVARCHAR2,
        p_cursor OUT SYS_REFCURSOR
    )
    IS
    BEGIN
        OPEN p_cursor FOR
        SELECT 
            Id, Name, Email, Phone, GameLevel, Password,
            Language, Theme, IsBlocked, CreatedDate, Role
        FROM VolleyHub_app.Users
        WHERE Email = p_email;
    END GET_USER_BY_EMAIL;
    
    PROCEDURE GET_ALL_USERS(
        p_cursor OUT SYS_REFCURSOR
    )
    IS
    BEGIN
        OPEN p_cursor FOR
        SELECT 
            Id, Name, Email, Phone, GameLevel, Password,
            Language, Theme, IsBlocked, CreatedDate, Role
        FROM VolleyHub_app.Users
        ORDER BY Name;
    END GET_ALL_USERS;
    
    FUNCTION USER_EXISTS(
        p_id IN NUMBER
    ) RETURN NUMBER
    IS
        v_count NUMBER;
    BEGIN
        SELECT COUNT(*) INTO v_count
        FROM VolleyHub_app.Users
        WHERE Id = p_id;
        
        RETURN v_count;
    END USER_EXISTS;
    
END UserOperations;
/

-- =============================================
-- ПАКЕТ ДЛЯ РАБОТЫ С ПОЛЬЗОВАТЕЛЯМИ (UserManagement)
-- =============================================
CREATE OR REPLACE PACKAGE VolleyHub_app.UserManagement AS
    
    -- Фильтрация пользователей по уровню игры
    PROCEDURE FILTER_USERS_BY_LEVEL(
        p_game_level IN NUMBER,
        p_cursor OUT SYS_REFCURSOR
    );
    
    -- Поиск пользователей
    PROCEDURE SEARCH_USERS(
        p_search_term IN NVARCHAR2,
        p_cursor OUT SYS_REFCURSOR
    );
    
    -- Получение пользователей отсортированных по имени
    PROCEDURE GET_USERS_SORTED_BY_NAME(
        p_cursor OUT SYS_REFCURSOR
    );
    
    -- Удаление пользователя
    PROCEDURE DELETE_USER(
        p_id IN NUMBER
    );
    
END UserManagement;
/

CREATE OR REPLACE PACKAGE BODY VolleyHub_app.UserManagement AS
    
    PROCEDURE FILTER_USERS_BY_LEVEL(
        p_game_level IN NUMBER,
        p_cursor OUT SYS_REFCURSOR
    )
    IS
    BEGIN
        OPEN p_cursor FOR
        SELECT 
            Id, Name, Email, Phone, GameLevel, Password,
            Language, Theme, IsBlocked, CreatedDate, Role
        FROM VolleyHub_app.Users
        WHERE GameLevel = p_game_level
        ORDER BY Name;
    END FILTER_USERS_BY_LEVEL;
    
    PROCEDURE SEARCH_USERS(
        p_search_term IN NVARCHAR2,
        p_cursor OUT SYS_REFCURSOR
    )
    IS
    BEGIN
        OPEN p_cursor FOR
        SELECT 
            Id, Name, Email, Phone, GameLevel, Password,
            Language, Theme, IsBlocked, CreatedDate, Role
        FROM VolleyHub_app.Users
        WHERE UPPER(Name) LIKE '%' || UPPER(p_search_term) || '%'
           OR UPPER(Email) LIKE '%' || UPPER(p_search_term) || '%'
           OR (Phone IS NOT NULL AND Phone LIKE '%' || p_search_term || '%')
        ORDER BY Name;
    END SEARCH_USERS;
    
    PROCEDURE GET_USERS_SORTED_BY_NAME(
        p_cursor OUT SYS_REFCURSOR
    )
    IS
    BEGIN
        OPEN p_cursor FOR
        SELECT 
            Id, Name, Email, Phone, GameLevel, Password,
            Language, Theme, IsBlocked, CreatedDate, Role
        FROM VolleyHub_app.Users
        ORDER BY Name;
    END GET_USERS_SORTED_BY_NAME;
    
    PROCEDURE DELETE_USER(
        p_id IN NUMBER
    )
    IS
    BEGIN
        -- Проверяем, есть ли у пользователя активные объявления
        FOR advert_rec IN (SELECT Id FROM VolleyHub_app.Adverts WHERE UserId = p_id AND Status = 0) LOOP
            -- Удаляем все связанные записи для каждого объявления
            DELETE FROM VolleyHub_app.AdvertParticipants WHERE AdvertId = advert_rec.Id;
            DELETE FROM VolleyHub_app.AdvertSubscribers WHERE AdvertId = advert_rec.Id;
            
            -- Обновляем уведомления
            UPDATE VolleyHub_app.Notifications SET RelatedAdvertId = NULL WHERE RelatedAdvertId = advert_rec.Id;
        END LOOP;
        
        -- Удаляем объявления пользователя
        DELETE FROM VolleyHub_app.Adverts WHERE UserId = p_id;
        
        -- Удаляем участие пользователя в других объявлениях
        DELETE FROM VolleyHub_app.AdvertParticipants WHERE UserId = p_id;
        DELETE FROM VolleyHub_app.AdvertSubscribers WHERE UserId = p_id;
        
        -- Удаляем уведомления пользователя
        DELETE FROM VolleyHub_app.Notifications WHERE UserId = p_id;
        
        -- Удаляем самого пользователя
        DELETE FROM VolleyHub_app.Users WHERE Id = p_id;
        
        COMMIT;
    END DELETE_USER;
    
END UserManagement;
/

-- =============================================
-- 8. ПАКЕТ ДЛЯ АДМИНИСТРАТОРОВ (AdminOperations)
-- =============================================

CREATE OR REPLACE PACKAGE VolleyHub_app.AdminOperations AS
    
    -- Блокировка/разблокировка пользователя
    PROCEDURE ToggleUserBlock(
        p_target_user_id IN NUMBER,
        p_admin_user_id IN NUMBER
    );
    
    -- Получение статистики
    PROCEDURE GetStatistics(
        p_stats OUT SYS_REFCURSOR
    );
    
    -- Получение списка всех пользователей
    PROCEDURE GetAllUsers(
        p_users OUT SYS_REFCURSOR
    );
    
    PROCEDURE DeleteAdvertAdmin(
        p_advert_id IN NUMBER,
        p_admin_id IN NUMBER,
        p_reason IN NVARCHAR2 DEFAULT NULL
    );
    
    -- Отправка массового уведомления
    PROCEDURE SendMassNotification(
        p_admin_user_id IN NUMBER,
        p_text IN NVARCHAR2,
        p_user_ids IN VARCHAR2 DEFAULT NULL -- NULL = всем пользователям
    );
    
    PROCEDURE BLOCK_USER(
        p_user_id IN NUMBER,
        p_admin_id IN NUMBER
    );
    
    PROCEDURE UNBLOCK_USER(
        p_user_id IN NUMBER,
        p_admin_id IN NUMBER
    );
    
    FUNCTION GET_USER_COUNT RETURN NUMBER;
    
    PROCEDURE GET_USER_STATISTICS(
        p_user_id IN NUMBER,
        p_stats OUT SYS_REFCURSOR
    );
    
END AdminOperations;
/

CREATE OR REPLACE PACKAGE BODY VolleyHub_app.AdminOperations AS
    
    PROCEDURE ToggleUserBlock(
        p_target_user_id IN NUMBER,
        p_admin_user_id IN NUMBER
    )
    IS
        v_admin_role NUMBER;
        v_current_status NUMBER;
    BEGIN
        -- Проверяем права администратора
        v_admin_role := VolleyHub_app.Auth_Package.GetUserRole(p_admin_user_id);
        
        IF v_admin_role != 0 AND v_admin_role != -1 THEN
            RAISE_APPLICATION_ERROR(-20021, 'Только администратор может блокировать пользователей');
        END IF;
        
        -- Проверяем, что не блокируем самого себя
        IF p_target_user_id = p_admin_user_id THEN
            RAISE_APPLICATION_ERROR(-20022, 'Нельзя заблокировать самого себя');
        END IF;
        
        -- Получаем текущий статус
        SELECT IsBlocked INTO v_current_status
        FROM VolleyHub_app.Users
        WHERE Id = p_target_user_id;
        
        -- Переключаем статус
        UPDATE VolleyHub_app.Users
        SET IsBlocked = CASE WHEN IsBlocked = 0 THEN 1 ELSE 0 END
        WHERE Id = p_target_user_id;
        
        -- Отправляем уведомление пользователю
        IF v_current_status = 0 THEN
            VolleyHub_app.NotificationOperations.SendSystemNotification(
                p_target_user_id,
                'Ваш аккаунт был заблокирован администратором.'
            );
        ELSE
            VolleyHub_app.NotificationOperations.SendSystemNotification(
                p_target_user_id,
                'Ваш аккаунт был разблокирован администратором.'
            );
        END IF;
        
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RAISE_APPLICATION_ERROR(-20023, 'Пользователь не найден');
    END ToggleUserBlock;
    
    PROCEDURE GetStatistics(
        p_stats OUT SYS_REFCURSOR
    )
    IS
    BEGIN
        OPEN p_stats FOR
        WITH stats AS (
            SELECT 
                (SELECT COUNT(*) FROM VolleyHub_app.Users) as total_users,
                (SELECT COUNT(*) FROM VolleyHub_app.Users WHERE IsBlocked = 1) as blocked_users,
                (SELECT COUNT(*) FROM VolleyHub_app.Adverts WHERE Status = 0) as active_adverts,
                (SELECT COUNT(*) FROM VolleyHub_app.Adverts 
                 WHERE CreatedDate >= SYSTIMESTAMP - INTERVAL '30' DAY) as adverts_last_month,
                (SELECT AVG(Cost) FROM VolleyHub_app.Adverts WHERE Status = 0) as avg_cost,
                (SELECT Address FROM (
                    SELECT Address, COUNT(*) as cnt
                    FROM VolleyHub_app.Adverts
                    GROUP BY Address
                    ORDER BY cnt DESC
                ) WHERE ROWNUM = 1) as most_popular_address,
                (SELECT GameLevel FROM (
                    SELECT GameLevel, COUNT(*) as cnt
                    FROM VolleyHub_app.Adverts
                    GROUP BY GameLevel
                    ORDER BY cnt DESC
                ) WHERE ROWNUM = 1) as most_popular_level
            FROM dual
        )
        SELECT * FROM stats;
    END GetStatistics;
    
    PROCEDURE GetAllUsers(
        p_users OUT SYS_REFCURSOR
    )
    IS
    BEGIN
        OPEN p_users FOR
        SELECT 
            u.*,
            (SELECT COUNT(*) FROM VolleyHub_app.Adverts a WHERE a.UserId = u.Id) as adverts_count,
            (SELECT COUNT(*) FROM VolleyHub_app.AdvertParticipants ap WHERE ap.UserId = u.Id) as participations_count
        FROM VolleyHub_app.Users u
        ORDER BY u.CreatedDate DESC;
    END GetAllUsers;
    
    PROCEDURE DeleteAdvertAdmin(
        p_advert_id IN NUMBER,
        p_admin_id IN NUMBER,
        p_reason IN NVARCHAR2 DEFAULT NULL
    )
    IS
        v_admin_role NUMBER;
        v_address VARCHAR2(400);
        v_creator_id NUMBER;
        v_creator_name VARCHAR2(200); 
        v_notification_text VARCHAR2(1000);
    BEGIN
        -- Проверяем права администратора
        v_admin_role := Auth_Package.GetUserRole(p_admin_id);
        
        IF v_admin_role != 0 THEN
            RAISE_APPLICATION_ERROR(-20021, 'Только администратор может удалять объявления');
        END IF;
        
        -- Получаем данные объявления и создателя
        BEGIN
            SELECT 
                a.Address, 
                a.UserId,
                u.Name
            INTO 
                v_address, 
                v_creator_id,
                v_creator_name
            FROM VolleyHub_app.Adverts a
            JOIN VolleyHub_app.Users u ON a.UserId = u.Id
            WHERE a.Id = p_advert_id;
        EXCEPTION
            WHEN NO_DATA_FOUND THEN
                RAISE_APPLICATION_ERROR(-20008, 'Объявление не найдено');
        END;
        
        -- Создаем уведомление для создателя с причиной
        IF p_reason IS NOT NULL THEN
            v_notification_text := 'Ваше объявление по адресу ' || v_address || 
                                 ' было удалено администратором.' || CHR(10) || CHR(10) || 
                                 'Причина: ' || p_reason;
        ELSE
            v_notification_text := 'Ваше объявление по адресу ' || v_address || 
                                 ' было удалено администратором.';
        END IF;
        
        INSERT INTO VolleyHub_app.Notifications (
            UserId, Text, CreatedDate, IsRead, NotificationType
        ) VALUES (
            v_creator_id,
            v_notification_text,
            SYSTIMESTAMP, 0, 0
        );
        
        -- Создаем уведомления для участников и подписчиков
        FOR rec IN (
            SELECT DISTINCT UserId 
            FROM (
                SELECT UserId FROM VolleyHub_app.AdvertParticipants 
                WHERE AdvertId = p_advert_id AND JoinStatus = 1 AND UserId != v_creator_id
                UNION
                SELECT UserId FROM VolleyHub_app.AdvertSubscribers 
                WHERE AdvertId = p_advert_id AND UserId != v_creator_id
            )
        ) LOOP
            INSERT INTO VolleyHub_app.Notifications (
                UserId, Text, CreatedDate, IsRead, NotificationType
            ) VALUES (
                rec.UserId,
                'Объявление по адресу ' || v_address || ' было удалено администратором',
                SYSTIMESTAMP, 0, 0
            );
        END LOOP;
        
        -- Обновляем существующие уведомления
        UPDATE VolleyHub_app.Notifications 
        SET RelatedAdvertId = NULL 
        WHERE RelatedAdvertId = p_advert_id;
        
        -- Удаляем связанные записи
        DELETE FROM VolleyHub_app.AdvertParticipants WHERE AdvertId = p_advert_id;
        DELETE FROM VolleyHub_app.AdvertSubscribers WHERE AdvertId = p_advert_id;
        
        -- Удаляем само объявление
        DELETE FROM VolleyHub_app.Adverts WHERE Id = p_advert_id;
        
        COMMIT;
        
    EXCEPTION
        WHEN OTHERS THEN
            RAISE_APPLICATION_ERROR(-20099, 'Ошибка админского удаления: ' || SQLERRM);
    END DeleteAdvertAdmin;
    
    PROCEDURE SendMassNotification(
        p_admin_user_id IN NUMBER,
        p_text IN NVARCHAR2,
        p_user_ids IN VARCHAR2 DEFAULT NULL
    )
    IS
        v_admin_role NUMBER;
        v_user_ids_arr DBMS_SQL.NUMBER_TABLE;
        v_count NUMBER := 0;
    BEGIN
        -- Проверяем права администратора
        v_admin_role := VolleyHub_app.Auth_Package.GetUserRole(p_admin_user_id);
        
        IF v_admin_role != 0 THEN
            RAISE_APPLICATION_ERROR(-20021, 'Только администратор может отправлять массовые уведомления');
        END IF;
        
        IF p_user_ids IS NULL THEN
            -- Отправляем всем пользователям
            FOR user_rec IN (SELECT Id FROM VolleyHub_app.Users WHERE Id != p_admin_user_id) LOOP
                VolleyHub_app.NotificationOperations.SendSystemNotification(
                    user_rec.Id,
                    p_text
                );
            END LOOP;
        ELSE
            -- Разделяем строку с ID пользователей
            FOR i IN 1..LENGTH(p_user_ids) - LENGTH(REPLACE(p_user_ids, ',', '')) + 1 LOOP
                v_user_ids_arr(i) := TO_NUMBER(TRIM(REGEXP_SUBSTR(p_user_ids, '[^,]+', 1, i)));
            END LOOP;
            
            -- Отправляем уведомления указанным пользователям
            FOR i IN 1..v_user_ids_arr.COUNT LOOP
                VolleyHub_app.NotificationOperations.SendSystemNotification(
                    v_user_ids_arr(i),
                    p_text
                );
            END LOOP;
        END IF;
        
    END SendMassNotification;
    
    -- Новые процедуры
    
    PROCEDURE BLOCK_USER(
        p_user_id IN NUMBER,
        p_admin_id IN NUMBER
    )
    IS
        v_admin_role NUMBER;
    BEGIN
        -- Проверяем права администратора
        v_admin_role := Auth_Package.GetUserRole(p_admin_id);
        
        IF v_admin_role != 0 THEN
            RAISE_APPLICATION_ERROR(-20021, 'Только администратор может блокировать пользователей');
        END IF;
        
        -- Проверяем, что не блокируем самого себя
        IF p_user_id = p_admin_id THEN
            RAISE_APPLICATION_ERROR(-20022, 'Нельзя заблокировать самого себя');
        END IF;
        
        -- Блокируем пользователя
        UPDATE VolleyHub_app.Users
        SET IsBlocked = 1
        WHERE Id = p_user_id;
        
        IF SQL%ROWCOUNT = 0 THEN
            RAISE_APPLICATION_ERROR(-20023, 'Пользователь не найден');
        END IF;
        
        -- Отправляем уведомление
        VolleyHub_app.NotificationOperations.SendSystemNotification(
            p_user_id,
            'Ваш аккаунт был заблокирован администратором.'
        );
        
    END BLOCK_USER;
    
    PROCEDURE UNBLOCK_USER(
        p_user_id IN NUMBER,
        p_admin_id IN NUMBER
    )
    IS
        v_admin_role NUMBER;
    BEGIN
        -- Проверяем права администратора
        v_admin_role := Auth_Package.GetUserRole(p_admin_id);
        
        IF v_admin_role != 0 THEN
            RAISE_APPLICATION_ERROR(-20021, 'Только администратор может разблокировать пользователей');
        END IF;
        
        -- Разблокируем пользователя
        UPDATE VolleyHub_app.Users
        SET IsBlocked = 0
        WHERE Id = p_user_id;
        
        IF SQL%ROWCOUNT = 0 THEN
            RAISE_APPLICATION_ERROR(-20023, 'Пользователь не найден');
        END IF;
        
        -- Отправляем уведомление
        VolleyHub_app.NotificationOperations.SendSystemNotification(
            p_user_id,
            'Ваш аккаунт был разблокирован администратором.'
        );
        
    END UNBLOCK_USER;
    
    FUNCTION GET_USER_COUNT RETURN NUMBER
    IS
        v_count NUMBER;
    BEGIN
        SELECT COUNT(*) INTO v_count
        FROM VolleyHub_app.Users;
        
        RETURN v_count;
    END GET_USER_COUNT;
    
    PROCEDURE GET_USER_STATISTICS(
        p_user_id IN NUMBER,
        p_stats OUT SYS_REFCURSOR
    )
    IS
    BEGIN
        OPEN p_stats FOR
        SELECT 
            (SELECT COUNT(*) FROM VolleyHub_app.Adverts WHERE UserId = p_user_id) as created_adverts,
            (SELECT COUNT(*) FROM VolleyHub_app.Adverts WHERE UserId = p_user_id AND Status = 0) as active_adverts,
            (SELECT COUNT(*) FROM VolleyHub_app.AdvertParticipants WHERE UserId = p_user_id) as participations,
            (SELECT COUNT(*) FROM VolleyHub_app.AdvertSubscribers WHERE UserId = p_user_id) as subscriptions,
            (SELECT COUNT(*) FROM VolleyHub_app.Notifications WHERE UserId = p_user_id AND IsRead = 0) as unread_notifications,
            (SELECT CreatedDate FROM VolleyHub_app.Users WHERE Id = p_user_id) as registration_date
        FROM dual;
    END GET_USER_STATISTICS;
    
END AdminOperations;
/

-- =============================================
-- 9. ГРАНТЫ НА ПРОЦЕДУРЫ ДЛЯ РАЗНЫХ РОЛЕЙ
-- =============================================

-- 10.1 Права для гостей (только просмотр)
GRANT EXECUTE ON VolleyHub_app.Auth_Package TO guest_role;
GRANT EXECUTE ON VolleyHub_app.AdvertOperations TO guest_role;
GRANT EXECUTE ON VolleyHub_app.UserOperations TO guest_role;

-- Ограничиваем доступ гостей только к функциям чтения
REVOKE EXECUTE ON VolleyHub_app.AdvertOperations FROM guest_role;
GRANT EXECUTE ON VolleyHub_app.Auth_Package TO guest_role;

-- Синонимы для целых пакетов
CREATE OR REPLACE PUBLIC SYNONYM Auth_Package FOR VolleyHub_app.Auth_Package;
CREATE OR REPLACE PUBLIC SYNONYM AdvertOperations FOR VolleyHub_app.AdvertOperations;
CREATE OR REPLACE PUBLIC SYNONYM ParticipationOperations FOR VolleyHub_app.ParticipationOperations;
CREATE OR REPLACE PUBLIC SYNONYM NotificationOperations FOR VolleyHub_app.NotificationOperations;
CREATE OR REPLACE PUBLIC SYNONYM AdminOperations FOR VolleyHub_app.AdminOperations;
CREATE OR REPLACE PUBLIC SYNONYM UserOperations FOR VolleyHub_app.UserOperations;
CREATE OR REPLACE PUBLIC SYNONYM UserManagement FOR VolleyHub_app.UserManagement;

-- 10.2 Права для обычных пользователей
GRANT EXECUTE ON VolleyHub_app.Auth_Package TO user_role;
GRANT EXECUTE ON VolleyHub_app.AdvertOperations TO user_role;
GRANT EXECUTE ON VolleyHub_app.ParticipationOperations TO user_role;
GRANT EXECUTE ON VolleyHub_app.NotificationOperations TO user_role;
GRANT EXECUTE ON VolleyHub_app.UserOperations TO user_role;

-- 10.3 Права для администраторов (все)
GRANT EXECUTE ON VolleyHub_app.AdminOperations TO admin_role;
GRANT EXECUTE ON VolleyHub_app.Auth_Package TO admin_role;
GRANT EXECUTE ON VolleyHub_app.AdvertOperations TO admin_role;
GRANT EXECUTE ON VolleyHub_app.ParticipationOperations TO admin_role;
GRANT EXECUTE ON VolleyHub_app.NotificationOperations TO admin_role;
GRANT EXECUTE ON VolleyHub_app.UserOperations TO admin_role;
GRANT EXECUTE ON VolleyHub_app.UserManagement TO admin_role;

-- =============================================
-- 11. ТРИГГЕР ДЛЯ АВТОМАТИЧЕСКОЙ ПРОВЕРКИ УВЕДОМЛЕНИЙ
-- =============================================

CREATE OR REPLACE TRIGGER VolleyHub_app.CheckReminderNotifications
AFTER INSERT OR UPDATE ON VolleyHub_app.Adverts
FOR EACH ROW
DECLARE
    PRAGMA AUTONOMOUS_TRANSACTION;
BEGIN
    -- Запускаем проверку уведомлений в фоновом режиме
    VolleyHub_app.NotificationOperations.CheckAndSendReminderNotifications;
    COMMIT;
EXCEPTION
    WHEN OTHERS THEN
        NULL; -- Игнорируем ошибки в триггере
END;
/
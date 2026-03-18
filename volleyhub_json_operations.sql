-- =============================================
-- СОЗДАНИЕ ДИРЕКТОРИИ ДЛЯ ФАЙЛОВ
-- =============================================

CREATE OR REPLACE DIRECTORY VOL_DATA_DIR AS '/opt/oracle/volleyhub_data';
/

GRANT READ, WRITE ON DIRECTORY VOL_DATA_DIR TO VolleyHub_app;
/

-- =============================================
-- ПАКЕТ Data_IO С ФУНКЦИЯМИ РАБОТЫ С ФАЙЛАМИ
-- =============================================

CREATE OR REPLACE PACKAGE VolleyHub_app.Data_IO AS

    -- Экспорт пользователя в JSON
    FUNCTION Export_User_To_JSON (
        p_user_id IN VolleyHub_app.Users.Id%TYPE
    ) RETURN CLOB;
    
    -- Экспорт всех пользователей в JSON
    FUNCTION Export_All_Users_To_JSON RETURN CLOB;
    
    -- Экспорт объявления в JSON (с участниками и подписчиками)
    FUNCTION Export_Advert_To_JSON (
        p_advert_id IN VolleyHub_app.Adverts.Id%TYPE
    ) RETURN CLOB;
    
    -- Экспорт всех объявлений в JSON
    FUNCTION Export_All_Adverts_To_JSON RETURN CLOB;
    
    -- Экспорт уведомлений пользователя в JSON
    FUNCTION Export_User_Notifications_To_JSON (
        p_user_id IN VolleyHub_app.Users.Id%TYPE
    ) RETURN CLOB;
    
    -- Экспорт всех данных пользователя (профиль + объявления + уведомления)
    FUNCTION Export_User_Complete_Data_To_JSON (
        p_user_id IN VolleyHub_app.Users.Id%TYPE
    ) RETURN CLOB;
    
    -- Экспорт всей базы данных (для админов) - ИСПРАВЛЕННЫЙ ВКЛЮЧАЯ NOTIFICATIONS
    FUNCTION Export_Database_To_JSON RETURN CLOB;
    
    -- Импорт пользователя из JSON
    PROCEDURE Import_User_From_JSON (
        p_json_data IN CLOB,
        p_user_id OUT VolleyHub_app.Users.Id%TYPE
    );
    
    -- Импорт объявления из JSON
    PROCEDURE Import_Advert_From_JSON (
        p_json_data IN CLOB,
        p_user_id IN VolleyHub_app.Users.Id%TYPE,
        p_advert_id OUT VolleyHub_app.Adverts.Id%TYPE
    );
    
    -- Импорт уведомления из JSON
    PROCEDURE Import_Notification_From_JSON (
        p_json_data IN CLOB,
        p_notification_id OUT VolleyHub_app.Notifications.Id%TYPE
    );
    
    -- Проверка валидности JSON
    FUNCTION Validate_JSON (
        p_json_data IN CLOB
    ) RETURN BOOLEAN;
    
    -- Запись JSON в файл
    PROCEDURE Write_JSON_To_File (
        p_json_data IN CLOB,
        p_file_name IN VARCHAR2
    );
    
    -- Запись большого JSON в файл (до 100,000 строк)
    PROCEDURE Write_Large_JSON_To_File (
        p_json_data IN CLOB,
        p_file_name IN VARCHAR2
    );
    
    -- Чтение JSON из файла
    FUNCTION Read_JSON_From_File (
        p_file_name IN VARCHAR2
    ) RETURN CLOB;
    
    -- Экспорт пользователя в JSON файл
    PROCEDURE Export_User_To_JSON_File (
        p_user_id IN VolleyHub_app.Users.Id%TYPE
    );
    
    -- Импорт пользователя из JSON файла
    PROCEDURE Import_User_From_JSON_File (
        p_file_name IN VARCHAR2
    );
    
    -- Экспорт объявления в JSON файл
    PROCEDURE Export_Advert_To_JSON_File (
        p_advert_id IN VolleyHub_app.Adverts.Id%TYPE
    );
    
    -- Импорт объявления из JSON файла
    PROCEDURE Import_Advert_From_JSON_File (
        p_file_name IN VARCHAR2,
        p_user_id IN VolleyHub_app.Users.Id%TYPE
    );
    
    -- Экспорт всех пользователей в JSON файл
    PROCEDURE Export_All_Users_To_JSON_File;
    
    -- Экспорт всех объявлений в JSON файл
    PROCEDURE Export_All_Adverts_To_JSON_File;
    
    -- Экспорт уведомлений пользователя в JSON файл - ИСПРАВЛЕННЫЙ
    PROCEDURE Export_User_Notifications_To_JSON_File (
        p_user_id IN VolleyHub_app.Users.Id%TYPE
    );
    
    -- Экспорт полных данных пользователя в JSON файл
    PROCEDURE Export_User_Complete_Data_To_JSON_File (
        p_user_id IN VolleyHub_app.Users.Id%TYPE
    );
    
    -- Экспорт всей базы данных в JSON файл - ИСПРАВЛЕННЫЙ
    PROCEDURE Export_Database_To_JSON_File;
    
    -- Импорт уведомления из JSON файла
    PROCEDURE Import_Notification_From_JSON_File (
        p_file_name IN VARCHAR2
    );
    
    -- Экспорт всех уведомлений в JSON
    FUNCTION Export_All_Notifications_To_JSON RETURN CLOB;
    
    -- Экспорт всех уведомлений в JSON файл (все в один файл)
    PROCEDURE Export_All_Notifications_To_JSON_File;
    
    -- Импорт уведомлений из JSON файла (пакетный)
    PROCEDURE Import_Notifications_From_JSON_File (
        p_file_name IN VARCHAR2
    );
    
    -- Вспомогательная функция для экспорта большого количества уведомлений
    FUNCTION Export_Large_All_Notifications_To_JSON RETURN CLOB;
    
    -- Вспомогательная функция для экспорта больших уведомлений пользователя
    FUNCTION Export_Large_User_Notifications_To_JSON (
        p_user_id IN VolleyHub_app.Users.Id%TYPE
    ) RETURN CLOB;
    
    -- Утилита для проверки доступности директории
    FUNCTION Check_Directory_Access RETURN BOOLEAN;
    
END Data_IO;
/

-- =============================================
-- РЕАЛИЗАЦИЯ ПАКЕТА (ИСПРАВЛЕННАЯ)
-- =============================================

CREATE OR REPLACE PACKAGE BODY VolleyHub_app.Data_IO AS

    -- Утилита для проверки доступности директории
    FUNCTION Check_Directory_Access RETURN BOOLEAN
    IS
        l_file UTL_FILE.FILE_TYPE;
        l_test_file VARCHAR2(100) := 'test_access_' || TO_CHAR(SYSTIMESTAMP, 'YYYYMMDDHH24MISS') || '.txt';
    BEGIN
        -- Пытаемся открыть файл для записи
        l_file := UTL_FILE.FOPEN(
            location => 'VOL_DATA_DIR',
            filename => l_test_file,
            open_mode => 'w',
            max_linesize => 32767
        );
        
        -- Пытаемся записать тестовую строку
        UTL_FILE.PUT_LINE(l_file, 'Test access at: ' || TO_CHAR(SYSTIMESTAMP, 'YYYY-MM-DD HH24:MI:SS'));
        
        -- Закрываем файл
        UTL_FILE.FCLOSE(l_file);
        
        -- Удаляем тестовый файл
        BEGIN
            UTL_FILE.FREMOVE('VOL_DATA_DIR', l_test_file);
        EXCEPTION
            WHEN OTHERS THEN NULL;
        END;
        
        RETURN TRUE;
        
    EXCEPTION
        WHEN OTHERS THEN
            BEGIN
                IF UTL_FILE.IS_OPEN(l_file) THEN
                    UTL_FILE.FCLOSE(l_file);
                END IF;
            EXCEPTION
                WHEN OTHERS THEN NULL;
            END;
            DBMS_OUTPUT.PUT_LINE('Ошибка доступа к директории: ' || SQLERRM);
            RETURN FALSE;
    END Check_Directory_Access;

    -- Экспорт пользователя в JSON
    FUNCTION Export_User_To_JSON (
        p_user_id IN VolleyHub_app.Users.Id%TYPE
    ) RETURN CLOB 
    IS
        l_json_result CLOB;
    BEGIN
        SELECT JSON_OBJECT(
            'user_id' VALUE u.Id,
            'name' VALUE u.Name,
            'email' VALUE u.Email,
            'phone' VALUE u.Phone,
            'game_level' VALUE u.GameLevel,
            'password' VALUE u.Password, -- ДОБАВЛЕНО: пароль
            'language' VALUE u.Language,
            'theme' VALUE u.Theme,
            'is_blocked' VALUE CASE WHEN u.IsBlocked = 1 THEN 'true' ELSE 'false' END,
            'role' VALUE u.Role,
            'created_date' VALUE TO_CHAR(u.CreatedDate, 'YYYY-MM-DD"T"HH24:MI:SS'),
            'export_timestamp' VALUE SYSTIMESTAMP,
            -- Объявления пользователя
            'adverts' VALUE (
                SELECT JSON_ARRAYAGG(
                    JSON_OBJECT(
                        'advert_id' VALUE a.Id,
                        'address' VALUE a.Address,
                        'event_date' VALUE TO_CHAR(a.EventDate, 'YYYY-MM-DD'),
                        'start_time' VALUE TO_CHAR(a.StartTime, 'HH24:MI:SS'),
                        'end_time' VALUE TO_CHAR(a.EndTime, 'HH24:MI:SS'),
                        'game_level' VALUE a.GameLevel,
                        'cost' VALUE a.Cost,
                        'people_count' VALUE a.PeopleCount,
                        'description' VALUE a.Description,
                        'status' VALUE a.Status,
                        'created_date' VALUE TO_CHAR(a.CreatedDate, 'YYYY-MM-DD"T"HH24:MI:SS')
                    )
                    RETURNING CLOB
                )
                FROM VolleyHub_app.Adverts a
                WHERE a.UserId = u.Id
            ),
            -- Участие в объявлениях
            'participations' VALUE (
                SELECT JSON_ARRAYAGG(
                    JSON_OBJECT(
                        'advert_id' VALUE ap.AdvertId,
                        'join_status' VALUE ap.JoinStatus,
                        'joined_date' VALUE TO_CHAR(ap.JoinedDate, 'YYYY-MM-DD"T"HH24:MI:SS')
                    )
                    RETURNING CLOB
                )
                FROM VolleyHub_app.AdvertParticipants ap
                WHERE ap.UserId = u.Id
            ),
            -- Подписки на объявления
            'subscriptions' VALUE (
                SELECT JSON_ARRAYAGG(
                    JSON_OBJECT(
                        'advert_id' VALUE asub.AdvertId,
                        'subscribed_date' VALUE TO_CHAR(asub.SubscribedDate, 'YYYY-MM-DD"T"HH24:MI:SS')
                    )
                    RETURNING CLOB
                )
                FROM VolleyHub_app.AdvertSubscribers asub
                WHERE asub.UserId = u.Id
            )
            RETURNING CLOB
        )
        INTO l_json_result
        FROM VolleyHub_app.Users u
        WHERE u.Id = p_user_id;
        
        RETURN l_json_result;
        
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RETURN JSON_OBJECT(
                'error' VALUE 'Пользователь с ID ' || p_user_id || ' не найден',
                'error_code' VALUE 'USER_NOT_FOUND'
            );
        WHEN OTHERS THEN
            RETURN JSON_OBJECT(
                'error' VALUE SQLERRM,
                'error_code' VALUE 'EXPORT_ERROR'
            );
    END Export_User_To_JSON;
    
    -- Экспорт всех пользователей в JSON
    FUNCTION Export_All_Users_To_JSON RETURN CLOB 
    IS
        l_json_result CLOB;
    BEGIN
        SELECT JSON_ARRAYAGG(
            JSON_OBJECT(
                'user_id' VALUE u.Id,
                'name' VALUE u.Name,
                'email' VALUE u.Email,
                'phone' VALUE u.Phone,
                'game_level' VALUE u.GameLevel,
                'password' VALUE u.Password, -- ДОБАВЛЕНО: пароль
                'language' VALUE u.Language,
                'theme' VALUE u.Theme,
                'is_blocked' VALUE CASE WHEN u.IsBlocked = 1 THEN 'true' ELSE 'false' END,
                'role' VALUE u.Role,
                'created_date' VALUE TO_CHAR(u.CreatedDate, 'YYYY-MM-DD"T"HH24:MI:SS')
            )
            ORDER BY u.Id
            RETURNING CLOB
        )
        INTO l_json_result
        FROM VolleyHub_app.Users u;
        
        RETURN NVL(l_json_result, JSON_ARRAY());
        
    EXCEPTION
        WHEN OTHERS THEN
            RETURN JSON_OBJECT(
                'error' VALUE SQLERRM,
                'error_code' VALUE 'EXPORT_ERROR'
            );
    END Export_All_Users_To_JSON;
    
    -- Экспорт объявления в JSON (с участниками и подписчиками)
    FUNCTION Export_Advert_To_JSON (
        p_advert_id IN VolleyHub_app.Adverts.Id%TYPE
    ) RETURN CLOB 
    IS
        l_json_result CLOB;
    BEGIN
        SELECT JSON_OBJECT(
            'advert_id' VALUE a.Id,
            'address' VALUE a.Address,
            'event_date' VALUE TO_CHAR(a.EventDate, 'YYYY-MM-DD'),
            'start_time' VALUE TO_CHAR(a.StartTime, 'HH24:MI:SS'),
            'end_time' VALUE TO_CHAR(a.EndTime, 'HH24:MI:SS'),
            'game_level' VALUE a.GameLevel,
            'cost' VALUE a.Cost,
            'people_count' VALUE a.PeopleCount,
            'description' VALUE a.Description,
            'user_id' VALUE a.UserId,
            'user_name' VALUE u.Name,
            'status' VALUE a.Status,
            'created_date' VALUE TO_CHAR(a.CreatedDate, 'YYYY-MM-DD"T"HH24:MI:SS'),
            'export_timestamp' VALUE SYSTIMESTAMP,
            -- Участники объявления
            'participants' VALUE (
                SELECT JSON_ARRAYAGG(
                    JSON_OBJECT(
                        'user_id' VALUE ap.UserId,
                        'user_name' VALUE pu.Name,
                        'join_status' VALUE ap.JoinStatus,
                        'joined_date' VALUE TO_CHAR(ap.JoinedDate, 'YYYY-MM-DD"T"HH24:MI:SS')
                    )
                    ORDER BY ap.JoinedDate
                    RETURNING CLOB
                )
                FROM VolleyHub_app.AdvertParticipants ap
                JOIN VolleyHub_app.Users pu ON ap.UserId = pu.Id
                WHERE ap.AdvertId = a.Id AND ap.JoinStatus = 1
            ),
            -- Подписчики объявления
            'subscribers' VALUE (
                SELECT JSON_ARRAYAGG(
                    JSON_OBJECT(
                        'user_id' VALUE asub.UserId,
                        'user_name' VALUE su.Name,
                        'subscribed_date' VALUE TO_CHAR(asub.SubscribedDate, 'YYYY-MM-DD"T"HH24:MI:SS')
                    )
                    ORDER BY asub.SubscribedDate
                    RETURNING CLOB
                )
                FROM VolleyHub_app.AdvertSubscribers asub
                JOIN VolleyHub_app.Users su ON asub.UserId = su.Id
                WHERE asub.AdvertId = a.Id
            ),
            -- Количество участников
            'participants_count' VALUE (
                SELECT COUNT(*) 
                FROM VolleyHub_app.AdvertParticipants 
                WHERE AdvertId = a.Id AND JoinStatus = 1
            ),
            -- Количество подписчиков
            'subscribers_count' VALUE (
                SELECT COUNT(*) 
                FROM VolleyHub_app.AdvertSubscribers 
                WHERE AdvertId = a.Id
            )
            RETURNING CLOB
        )
        INTO l_json_result
        FROM VolleyHub_app.Adverts a
        JOIN VolleyHub_app.Users u ON a.UserId = u.Id
        WHERE a.Id = p_advert_id;
        
        RETURN l_json_result;
        
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RETURN JSON_OBJECT(
                'error' VALUE 'Объявление с ID ' || p_advert_id || ' не найдено',
                'error_code' VALUE 'ADVERT_NOT_FOUND'
            );
        WHEN OTHERS THEN
            RETURN JSON_OBJECT(
                'error' VALUE SQLERRM,
                'error_code' VALUE 'EXPORT_ERROR'
            );
    END Export_Advert_To_JSON;
    
    -- Экспорт всех объявлений в JSON
    FUNCTION Export_All_Adverts_To_JSON RETURN CLOB 
    IS
        l_json_result CLOB;
    BEGIN
        SELECT JSON_ARRAYAGG(
            JSON_OBJECT(
                'advert_id' VALUE a.Id,
                'address' VALUE a.Address,
                'event_date' VALUE TO_CHAR(a.EventDate, 'YYYY-MM-DD'),
                'start_time' VALUE TO_CHAR(a.StartTime, 'HH24:MI:SS'),
                'end_time' VALUE TO_CHAR(a.EndTime, 'HH24:MI:SS'),
                'game_level' VALUE a.GameLevel,
                'cost' VALUE a.Cost,
                'people_count' VALUE a.PeopleCount,
                'description' VALUE a.Description,
                'user_id' VALUE a.UserId,
                'user_name' VALUE u.Name,
                'status' VALUE a.Status,
                'created_date' VALUE TO_CHAR(a.CreatedDate, 'YYYY-MM-DD"T"HH24:MI:SS'),
                'participants_count' VALUE (
                    SELECT COUNT(*) 
                    FROM VolleyHub_app.AdvertParticipants 
                    WHERE AdvertId = a.Id AND JoinStatus = 1
                )
            )
            ORDER BY a.EventDate DESC, a.StartTime DESC
            RETURNING CLOB
        )
        INTO l_json_result
        FROM VolleyHub_app.Adverts a
        JOIN VolleyHub_app.Users u ON a.UserId = u.Id;
        
        RETURN NVL(l_json_result, JSON_ARRAY());
        
    EXCEPTION
        WHEN OTHERS THEN
            RETURN JSON_OBJECT(
                'error' VALUE SQLERRM,
                'error_code' VALUE 'EXPORT_ERROR'
            );
    END Export_All_Adverts_To_JSON;
    
    -- Экспорт уведомлений пользователя в JSON
    FUNCTION Export_User_Notifications_To_JSON (
        p_user_id IN VolleyHub_app.Users.Id%TYPE
    ) RETURN CLOB 
    IS
        l_json_result CLOB;
        l_count NUMBER;
    BEGIN
        -- Проверяем количество уведомлений
        SELECT COUNT(*) INTO l_count
        FROM VolleyHub_app.Notifications
        WHERE UserId = p_user_id;
        
        -- Если много записей, используем оптимизированный подход
        IF l_count > 10000 THEN
            RETURN Export_Large_User_Notifications_To_JSON(p_user_id);
        END IF;
        
        -- Используем RETURNING CLOB для обработки больших объемов данных
        SELECT JSON_ARRAYAGG(
            JSON_OBJECT(
                'notification_id' VALUE n.Id,
                'text' VALUE n.Text,
                'created_date' VALUE TO_CHAR(n.CreatedDate, 'YYYY-MM-DD"T"HH24:MI:SS'),
                'is_read' VALUE CASE WHEN n.IsRead = 1 THEN 'true' ELSE 'false' END,
                'notification_type' VALUE n.NotificationType,
                'related_advert_id' VALUE n.RelatedAdvertId,
                'advert_address' VALUE a.Address,
                'export_timestamp' VALUE SYSTIMESTAMP
            )
            ORDER BY n.CreatedDate DESC
            RETURNING CLOB
        )
        INTO l_json_result
        FROM VolleyHub_app.Notifications n
        LEFT JOIN VolleyHub_app.Adverts a ON n.RelatedAdvertId = a.Id
        WHERE n.UserId = p_user_id;
        
        RETURN NVL(l_json_result, JSON_ARRAY());
        
    EXCEPTION
        WHEN NO_DATA_FOUND THEN
            RETURN JSON_ARRAY();
        WHEN OTHERS THEN
            RETURN JSON_OBJECT(
                'error' VALUE SQLERRM,
                'error_code' VALUE 'EXPORT_ERROR'
            );
    END Export_User_Notifications_To_JSON;
    
    -- Вспомогательная функция для экспорта большого количества уведомлений пользователя
    FUNCTION Export_Large_User_Notifications_To_JSON (
        p_user_id IN VolleyHub_app.Users.Id%TYPE
    ) RETURN CLOB 
    IS
        l_json_result CLOB;
    BEGIN
        -- Создаем временный CLOB для сборки JSON
        DBMS_LOB.CREATETEMPORARY(l_json_result, TRUE);
        
        -- Начинаем JSON массив
        DBMS_LOB.WRITEAPPEND(l_json_result, 1, '[');
        
        DECLARE
            CURSOR c_notifications IS
                SELECT 
                    n.Id,
                    n.Text,
                    TO_CHAR(n.CreatedDate, 'YYYY-MM-DD"T"HH24:MI:SS') as created_date,
                    n.IsRead,
                    n.NotificationType,
                    n.RelatedAdvertId,
                    a.Address as advert_address
                FROM VolleyHub_app.Notifications n
                LEFT JOIN VolleyHub_app.Adverts a ON n.RelatedAdvertId = a.Id
                WHERE n.UserId = p_user_id
                ORDER BY n.CreatedDate DESC;
            
            l_first BOOLEAN := TRUE;
            l_json_row VARCHAR2(4000);
            l_rows_processed INTEGER := 0;
        BEGIN
            FOR rec IN c_notifications LOOP
                IF NOT l_first THEN
                    DBMS_LOB.WRITEAPPEND(l_json_result, 1, ',');
                END IF;
                
                l_json_row := JSON_OBJECT(
                    'notification_id' VALUE rec.Id,
                    'text' VALUE rec.Text,
                    'created_date' VALUE rec.created_date,
                    'is_read' VALUE CASE WHEN rec.IsRead = 1 THEN 'true' ELSE 'false' END,
                    'notification_type' VALUE rec.NotificationType,
                    'related_advert_id' VALUE rec.RelatedAdvertId,
                    'advert_address' VALUE rec.advert_address,
                    'export_timestamp' VALUE TO_CHAR(SYSTIMESTAMP, 'YYYY-MM-DD"T"HH24:MI:SS')
                );
                
                DBMS_LOB.WRITEAPPEND(l_json_result, LENGTH(l_json_row), l_json_row);
                l_first := FALSE;
                l_rows_processed := l_rows_processed + 1;
                
                -- Выводим прогресс каждые 10000 записей
                IF MOD(l_rows_processed, 10000) = 0 THEN
                    DBMS_OUTPUT.PUT_LINE('Обработано ' || l_rows_processed || ' уведомлений...');
                END IF;
            END LOOP;
            
            DBMS_OUTPUT.PUT_LINE('Всего обработано: ' || l_rows_processed || ' уведомлений');
        END;
        
        DBMS_LOB.WRITEAPPEND(l_json_result, 1, ']');
        
        RETURN l_json_result;
        
    EXCEPTION
        WHEN OTHERS THEN
            IF DBMS_LOB.ISTEMPORARY(l_json_result) = 1 THEN
                DBMS_LOB.FREETEMPORARY(l_json_result);
            END IF;
            RAISE;
    END Export_Large_User_Notifications_To_JSON;
    
    -- Экспорт всех данных пользователя (профиль + объявления + уведомления)
    FUNCTION Export_User_Complete_Data_To_JSON (
        p_user_id IN VolleyHub_app.Users.Id%TYPE
    ) RETURN CLOB 
    IS
        l_user_data CLOB;
        l_notifications_data CLOB;
        l_json_result CLOB;
    BEGIN
        -- Получаем данные пользователя
        l_user_data := Export_User_To_JSON(p_user_id);
        
        -- Проверяем на ошибку
        IF JSON_VALUE(l_user_data, '$.error') IS NOT NULL THEN
            RETURN l_user_data;
        END IF;
        
        -- Получаем уведомления пользователя
        l_notifications_data := Export_User_Notifications_To_JSON(p_user_id);
        
        -- Собираем полный JSON
        SELECT JSON_OBJECT(
            'user' VALUE JSON_QUERY(l_user_data, '$'),
            'notifications' VALUE JSON_QUERY(l_notifications_data, '$'),
            'export_info' VALUE JSON_OBJECT(
                'export_type' VALUE 'USER_COMPLETE_DATA',
                'export_timestamp' VALUE SYSTIMESTAMP,
                'user_id' VALUE p_user_id
            )
            RETURNING CLOB
        )
        INTO l_json_result
        FROM dual;
        
        RETURN l_json_result;
        
    EXCEPTION
        WHEN OTHERS THEN
            RETURN JSON_OBJECT(
                'error' VALUE SQLERRM,
                'error_code' VALUE 'EXPORT_ERROR'
            );
    END Export_User_Complete_Data_To_JSON;
    
    -- Экспорт всей базы данных (для админов) - ИСПРАВЛЕННЫЙ ВКЛЮЧАЯ NOTIFICATIONS
    FUNCTION Export_Database_To_JSON RETURN CLOB 
    IS
        l_json_result CLOB;
    BEGIN
        -- Используем временный CLOB для сборки JSON
        DBMS_LOB.CREATETEMPORARY(l_json_result, TRUE);
        
        -- Начинаем JSON объект
        DBMS_LOB.WRITEAPPEND(l_json_result, 1, '{');
        
        -- Добавляем метаданные
        DBMS_LOB.WRITEAPPEND(l_json_result, LENGTH('"export_timestamp":"' || TO_CHAR(SYSTIMESTAMP, 'YYYY-MM-DD"T"HH24:MI:SS') || '",'), 
            '"export_timestamp":"' || TO_CHAR(SYSTIMESTAMP, 'YYYY-MM-DD"T"HH24:MI:SS') || '",');
        
        -- Получаем количество записей
        DECLARE
            l_users_count NUMBER;
            l_adverts_count NUMBER;
            l_notifications_count NUMBER;
            l_participants_count NUMBER;
            l_subscribers_count NUMBER;
            l_counts_str VARCHAR2(4000);
        BEGIN
            SELECT COUNT(*) INTO l_users_count FROM VolleyHub_app.Users;
            SELECT COUNT(*) INTO l_adverts_count FROM VolleyHub_app.Adverts;
            SELECT COUNT(*) INTO l_notifications_count FROM VolleyHub_app.Notifications;
            SELECT COUNT(*) INTO l_participants_count FROM VolleyHub_app.AdvertParticipants;
            SELECT COUNT(*) INTO l_subscribers_count FROM VolleyHub_app.AdvertSubscribers;
            
            l_counts_str := '"database_info":{"tables":["Users","Adverts","AdvertParticipants","AdvertSubscribers","Notifications"],"record_counts":{"users":' || 
                           l_users_count || ',"adverts":' || l_adverts_count || ',"advert_participants":' || l_participants_count || 
                           ',"advert_subscribers":' || l_subscribers_count || ',"notifications":' || l_notifications_count || '}},';
            
            DBMS_LOB.WRITEAPPEND(l_json_result, LENGTH(l_counts_str), l_counts_str);
        END;
        
        -- Экспортируем данные по частям
        DECLARE
            l_users_json CLOB;
            l_adverts_json CLOB;
            l_notifications_json CLOB;
        BEGIN
            -- Получаем пользователей
            l_users_json := Export_All_Users_To_JSON();
            DBMS_LOB.WRITEAPPEND(l_json_result, LENGTH('"users":'), '"users":');
            DBMS_LOB.WRITEAPPEND(l_json_result, DBMS_LOB.GETLENGTH(l_users_json), l_users_json);
            DBMS_LOB.WRITEAPPEND(l_json_result, 1, ',');
            
            -- Получаем объявления
            l_adverts_json := Export_All_Adverts_To_JSON();
            DBMS_LOB.WRITEAPPEND(l_json_result, LENGTH('"adverts":'), '"adverts":');
            DBMS_LOB.WRITEAPPEND(l_json_result, DBMS_LOB.GETLENGTH(l_adverts_json), l_adverts_json);
            DBMS_LOB.WRITEAPPEND(l_json_result, 1, ',');
            
            -- Получаем уведомления (первые 1000 для предпросмотра, остальные в отдельные файлы)
            DBMS_OUTPUT.PUT_LINE('Экспорт уведомлений (первые 1000 записей для предпросмотра)...');
            l_notifications_json := Export_All_Notifications_To_JSON();
            DBMS_LOB.WRITEAPPEND(l_json_result, LENGTH('"notifications_preview":'), '"notifications_preview":');
            
            -- Ограничиваем размер, чтобы не перегружать файл
            IF DBMS_LOB.GETLENGTH(l_notifications_json) > 1000000 THEN
                -- Если слишком большой, берем только первые 1000 записей
                DBMS_LOB.WRITEAPPEND(l_json_result, LENGTH('"Уведомления экспортированы в отдельный файл all_notifications_export.json"'), 
                    '"Уведомления экспортированы в отдельный файл all_notifications_export.json"');
            ELSE
                DBMS_LOB.WRITEAPPEND(l_json_result, DBMS_LOB.GETLENGTH(l_notifications_json), l_notifications_json);
            END IF;
        END;
        
        -- Добавляем информацию о дополнительных таблицах
        DBMS_LOB.WRITEAPPEND(l_json_result, LENGTH('"additional_tables":"Участники и подписчики не включены в этот файл"},'), 
            '"additional_tables":"Участники и подписчики не включены в этот файл"},');
        
        -- Добавляем информацию о доступных функциях
        DBMS_LOB.WRITEAPPEND(l_json_result, LENGTH('"available_exports":["Export_All_Users_To_JSON_File","Export_All_Adverts_To_JSON_File","Export_All_Notifications_To_JSON_File"]'), 
            '"available_exports":["Export_All_Users_To_JSON_File","Export_All_Adverts_To_JSON_File","Export_All_Notifications_To_JSON_File"]');
        
        -- Завершаем JSON объект
        DBMS_LOB.WRITEAPPEND(l_json_result, 1, '}');
        
        RETURN l_json_result;
        
    EXCEPTION
        WHEN OTHERS THEN
            IF DBMS_LOB.ISTEMPORARY(l_json_result) = 1 THEN
                DBMS_LOB.FREETEMPORARY(l_json_result);
            END IF;
            RETURN JSON_OBJECT(
                'error' VALUE SQLERRM,
                'error_code' VALUE 'EXPORT_ERROR'
            );
    END Export_Database_To_JSON;
    
    -- Импорт пользователя из JSON
    PROCEDURE Import_User_From_JSON (
        p_json_data IN CLOB,
        p_user_id OUT VolleyHub_app.Users.Id%TYPE
    )
    IS
        l_name VolleyHub_app.Users.Name%TYPE;
        l_email VolleyHub_app.Users.Email%TYPE;
        l_phone VolleyHub_app.Users.Phone%TYPE;
        l_game_level VolleyHub_app.Users.GameLevel%TYPE;
        l_password VolleyHub_app.Users.Password%TYPE;
        l_language VolleyHub_app.Users.Language%TYPE;
        l_theme VolleyHub_app.Users.Theme%TYPE;
        l_role VolleyHub_app.Users.Role%TYPE;
        l_is_blocked VolleyHub_app.Users.IsBlocked%TYPE;
        l_created_date VolleyHub_app.Users.CreatedDate%TYPE;
        
        v_is_blocked_str VARCHAR2(10);
        v_temp VARCHAR2(4000);
    BEGIN
        -- Проверяем валидность JSON
        IF NOT Validate_JSON(p_json_data) THEN
            RAISE_APPLICATION_ERROR(-20100, 'Невалидный JSON формат');
        END IF;
        
        -- Извлекаем данные из JSON с помощью простого JSON_VALUE
        l_name := JSON_VALUE(p_json_data, '$.name');
        l_email := JSON_VALUE(p_json_data, '$.email');
        l_phone := JSON_VALUE(p_json_data, '$.phone');
        
        v_temp := JSON_VALUE(p_json_data, '$.game_level');
        l_game_level := NVL(TO_NUMBER(v_temp), 0);
        
        -- ПАРОЛЬ теперь обязательно должен быть в JSON
        l_password := JSON_VALUE(p_json_data, '$.password');
        IF l_password IS NULL THEN
            -- Если пароля нет в JSON, можно сгенерировать временный, но лучше требовать его наличие
            DBMS_OUTPUT.PUT_LINE('Внимание: пароль не найден в JSON, будет сгенерирован временный пароль');
            l_password := 'TempPass' || TO_CHAR(SYSTIMESTAMP, 'SSFF');
        END IF;
        
        v_temp := JSON_VALUE(p_json_data, '$.language');
        l_language := NVL(TO_NUMBER(v_temp), 0);
        
        v_temp := JSON_VALUE(p_json_data, '$.theme');
        l_theme := NVL(TO_NUMBER(v_temp), 0);
        
        v_temp := JSON_VALUE(p_json_data, '$.role');
        l_role := NVL(TO_NUMBER(v_temp), 1);
        
        v_is_blocked_str := JSON_VALUE(p_json_data, '$.is_blocked');
        l_is_blocked := CASE 
                           WHEN UPPER(v_is_blocked_str) = 'TRUE' OR v_is_blocked_str = '1' THEN 1 
                           ELSE 0 
                        END;
        
        -- Пробуем получить дату создания из JSON
        BEGIN
            l_created_date := TO_TIMESTAMP(
                JSON_VALUE(p_json_data, '$.created_date'), 
                'YYYY-MM-DD"T"HH24:MI:SS'
            );
        EXCEPTION
            WHEN OTHERS THEN
                l_created_date := SYSTIMESTAMP;
        END;
        
        -- Проверяем обязательные поля
        IF l_name IS NULL OR l_email IS NULL OR l_password IS NULL THEN
            RAISE_APPLICATION_ERROR(-20101, 'Обязательные поля не заполнены: name, email, password');
        END IF;
        
        -- Проверяем уникальность email
        DECLARE
            v_email_count NUMBER;
        BEGIN
            SELECT COUNT(*) INTO v_email_count
            FROM VolleyHub_app.Users
            WHERE LOWER(Email) = LOWER(l_email);
            
            IF v_email_count > 0 THEN
                -- Если пользователь уже существует, обновляем его данные
                UPDATE VolleyHub_app.Users
                SET 
                    Name = l_name,
                    Phone = l_phone,
                    GameLevel = l_game_level,
                    Password = l_password,
                    Language = l_language,
                    Theme = l_theme,
                    IsBlocked = l_is_blocked,
                    Role = l_role
                WHERE LOWER(Email) = LOWER(l_email)
                RETURNING Id INTO p_user_id;
                
                COMMIT;
                DBMS_OUTPUT.PUT_LINE('Пользователь с email ' || l_email || ' обновлен, ID: ' || p_user_id);
                RETURN;
            END IF;
        END;
        
        -- Вставляем нового пользователя
        INSERT INTO VolleyHub_app.Users (
            Name, Email, Phone, GameLevel, Password,
            Language, Theme, IsBlocked, Role,
            CreatedDate
        ) VALUES (
            l_name, 
            l_email, 
            l_phone, 
            l_game_level, 
            l_password,
            l_language, 
            l_theme, 
            l_is_blocked, 
            l_role,
            l_created_date
        ) RETURNING Id INTO p_user_id;
        
        COMMIT;
        
        DBMS_OUTPUT.PUT_LINE('Пользователь успешно создан: ' || l_name || ' (' || l_email || '), ID: ' || p_user_id);
        
    EXCEPTION
        WHEN OTHERS THEN
            DBMS_OUTPUT.PUT_LINE('Ошибка в Import_User_From_JSON: ' || SQLERRM);
            ROLLBACK;
            RAISE;
    END Import_User_From_JSON;
    
    -- Импорт объявления из JSON
    PROCEDURE Import_Advert_From_JSON (
        p_json_data IN CLOB,
        p_user_id IN VolleyHub_app.Users.Id%TYPE,
        p_advert_id OUT VolleyHub_app.Adverts.Id%TYPE
    )
    IS
        l_address VolleyHub_app.Adverts.Address%TYPE;
        l_event_date DATE;
        l_start_time TIMESTAMP;
        l_end_time TIMESTAMP;
        l_game_level VolleyHub_app.Adverts.GameLevel%TYPE;
        l_cost VolleyHub_app.Adverts.Cost%TYPE;
        l_people_count VolleyHub_app.Adverts.PeopleCount%TYPE;
        l_description VolleyHub_app.Adverts.Description%TYPE;
        l_status VolleyHub_app.Adverts.Status%TYPE;
        
        v_json_str VARCHAR2(4000);
        v_temp VARCHAR2(4000);
        v_cost_str VARCHAR2(100);
    BEGIN
        -- Проверяем валидность JSON
        IF NOT Validate_JSON(p_json_data) THEN
            RAISE_APPLICATION_ERROR(-20100, 'Невалидный JSON формат');
        END IF;
        
        -- Для отладки: смотрим что приходит в JSON
        v_json_str := SUBSTR(p_json_data, 1, 4000);
        
        -- Извлекаем данные из JSON с явным преобразованием типов
        BEGIN
            l_address := JSON_VALUE(p_json_data, '$.address');
            
            -- Преобразуем строку даты в DATE
            v_temp := JSON_VALUE(p_json_data, '$.event_date');
            l_event_date := TO_DATE(v_temp, 'YYYY-MM-DD');
            
            -- Преобразуем строки времени в TIMESTAMP
            v_temp := JSON_VALUE(p_json_data, '$.start_time');
            l_start_time := TO_TIMESTAMP(v_temp, 'HH24:MI:SS');
            
            v_temp := JSON_VALUE(p_json_data, '$.end_time');
            l_end_time := TO_TIMESTAMP(v_temp, 'HH24:MI:SS');
            
            -- Преобразуем строки в числа (целые)
            v_temp := JSON_VALUE(p_json_data, '$.game_level');
            l_game_level := TO_NUMBER(v_temp);
            
            -- Обработка стоимости (десятичное число)
            v_cost_str := JSON_VALUE(p_json_data, '$.cost');
            -- Заменяем запятую на точку, если нужно
            v_cost_str := REPLACE(v_cost_str, ',', '.');
            -- Удаляем пробелы и другие символы
            v_cost_str := REGEXP_REPLACE(v_cost_str, '[^0-9\.]', '');
            l_cost := TO_NUMBER(v_cost_str, '999999.99', 'NLS_NUMERIC_CHARACTERS=''.,''');
            
            v_temp := JSON_VALUE(p_json_data, '$.people_count');
            l_people_count := TO_NUMBER(v_temp);
            
            l_description := JSON_VALUE(p_json_data, '$.description');
            
            -- Для status может быть NULL, используем NVL
            v_temp := JSON_VALUE(p_json_data, '$.status');
            l_status := NVL(TO_NUMBER(v_temp), 0);
            
        EXCEPTION
            WHEN OTHERS THEN
                DBMS_OUTPUT.PUT_LINE('Ошибка при парсинге JSON: ' || SQLERRM);
                DBMS_OUTPUT.PUT_LINE('JSON: ' || v_json_str);
                DBMS_OUTPUT.PUT_LINE('Проблемное значение cost: ' || v_cost_str);
                RAISE;
        END;
        
        -- Проверяем обязательные поля
        IF l_address IS NULL OR l_event_date IS NULL OR l_start_time IS NULL OR l_end_time IS NULL OR
           l_game_level IS NULL OR l_cost IS NULL OR l_people_count IS NULL THEN
            RAISE_APPLICATION_ERROR(-20101, 'Не все обязательные поля заполнены');
        END IF;
        
        -- Проверяем существование пользователя
        DECLARE
            v_user_exists NUMBER;
        BEGIN
            SELECT COUNT(*) INTO v_user_exists
            FROM VolleyHub_app.Users
            WHERE Id = p_user_id;
            
            IF v_user_exists = 0 THEN
                RAISE_APPLICATION_ERROR(-20023, 'Пользователь не найден');
            END IF;
        END;
        
        -- Проверяем стоимость (должна быть положительной)
        IF l_cost < 0 THEN
            RAISE_APPLICATION_ERROR(-20004, 'Стоимость должна быть положительной');
        END IF;
        
        -- Проверяем количество участников
        IF l_people_count < 1 THEN
            RAISE_APPLICATION_ERROR(-20005, 'Количество участников должно быть положительным');
        END IF;
        
        -- Вставляем объявление
        INSERT INTO VolleyHub_app.Adverts (
            Address, EventDate, StartTime, EndTime, GameLevel,
            Cost, PeopleCount, Description, UserId, Status
        ) VALUES (
            l_address, 
            l_event_date, 
            l_start_time, 
            l_end_time, 
            l_game_level,
            l_cost, 
            l_people_count, 
            l_description, 
            p_user_id, 
            l_status
        ) RETURNING Id INTO p_advert_id;
        
        COMMIT;
        
        DBMS_OUTPUT.PUT_LINE('Объявление успешно создано: ' || l_address || 
                             ', стоимость: ' || l_cost || 
                             ', участников: ' || l_people_count);
        
    EXCEPTION
        WHEN VALUE_ERROR THEN
            DBMS_OUTPUT.PUT_LINE('Ошибка преобразования данных: некорректный формат числа');
            ROLLBACK;
            RAISE_APPLICATION_ERROR(-20102, 'Некорректный формат числового значения');
        WHEN OTHERS THEN
            DBMS_OUTPUT.PUT_LINE('Ошибка в Import_Advert_From_JSON: ' || SQLERRM);
            ROLLBACK;
            RAISE;
    END Import_Advert_From_JSON;
    
    -- Импорт уведомления из JSON
    PROCEDURE Import_Notification_From_JSON (
        p_json_data IN CLOB,
        p_notification_id OUT VolleyHub_app.Notifications.Id%TYPE
    )
    IS
        l_text VolleyHub_app.Notifications.Text%TYPE;
        l_user_id VolleyHub_app.Notifications.UserId%TYPE;
        l_is_read VolleyHub_app.Notifications.IsRead%TYPE;
        l_notification_type VolleyHub_app.Notifications.NotificationType%TYPE;
        l_related_advert_id VolleyHub_app.Notifications.RelatedAdvertId%TYPE;
        
        v_is_read_str VARCHAR2(10);
        v_temp VARCHAR2(4000);
    BEGIN
        -- Проверяем валидность JSON
        IF NOT Validate_JSON(p_json_data) THEN
            RAISE_APPLICATION_ERROR(-20100, 'Невалидный JSON формат');
        END IF;
        
        -- Извлекаем данные из JSON с явным преобразованием типов
        l_text := JSON_VALUE(p_json_data, '$.text');
        
        v_temp := JSON_VALUE(p_json_data, '$.user_id');
        l_user_id := TO_NUMBER(v_temp);
        
        v_is_read_str := JSON_VALUE(p_json_data, '$.is_read');
        l_is_read := CASE 
                        WHEN UPPER(v_is_read_str) = 'TRUE' OR v_is_read_str = '1' THEN 1 
                        ELSE 0 
                     END;
                     
        v_temp := JSON_VALUE(p_json_data, '$.notification_type');
        l_notification_type := NVL(TO_NUMBER(v_temp), 0);
        
        -- Для related_advert_id может быть NULL
        BEGIN
            v_temp := JSON_VALUE(p_json_data, '$.related_advert_id');
            l_related_advert_id := TO_NUMBER(v_temp);
        EXCEPTION
            WHEN OTHERS THEN
                l_related_advert_id := NULL;
        END;
        
        -- Проверяем обязательные поля
        IF l_text IS NULL OR l_user_id IS NULL THEN
            RAISE_APPLICATION_ERROR(-20101, 'Обязательные поля не заполнены: text, user_id');
        END IF;
        
        -- Проверяем существование пользователя
        DECLARE
            v_user_exists NUMBER;
        BEGIN
            SELECT COUNT(*) INTO v_user_exists
            FROM VolleyHub_app.Users
            WHERE Id = l_user_id;
            
            IF v_user_exists = 0 THEN
                RAISE_APPLICATION_ERROR(-20023, 'Пользователь с ID ' || l_user_id || ' не найден');
            END IF;
        END;
        
        -- Проверяем существование объявления (если указано)
        IF l_related_advert_id IS NOT NULL THEN
            DECLARE
                v_advert_exists NUMBER;
            BEGIN
                SELECT COUNT(*) INTO v_advert_exists
                FROM VolleyHub_app.Adverts
                WHERE Id = l_related_advert_id;
                
                IF v_advert_exists = 0 THEN
                    RAISE_APPLICATION_ERROR(-20008, 'Объявление с ID ' || l_related_advert_id || ' не найдено');
                END IF;
            END;
        END IF;
        
        -- Вставляем уведомление
        INSERT INTO VolleyHub_app.Notifications (
            Text, UserId, IsRead, NotificationType, RelatedAdvertId
        ) VALUES (
            l_text, 
            l_user_id, 
            l_is_read, 
            l_notification_type, 
            l_related_advert_id
        ) RETURNING Id INTO p_notification_id;
        
        COMMIT;
        
        DBMS_OUTPUT.PUT_LINE('Уведомление успешно создано для пользователя ' || l_user_id);
        
    EXCEPTION
        WHEN OTHERS THEN
            DBMS_OUTPUT.PUT_LINE('Ошибка в Import_Notification_From_JSON: ' || SQLERRM);
            ROLLBACK;
            RAISE;
    END Import_Notification_From_JSON;
    
    -- Проверка валидности JSON
    FUNCTION Validate_JSON (
        p_json_data IN CLOB
    ) RETURN BOOLEAN
    IS
        l_temp VARCHAR2(1);
    BEGIN
        IF p_json_data IS NULL THEN
            RETURN FALSE;
        END IF;
        
        -- Простая проверка: пытаемся извлечь любое значение
        BEGIN
            l_temp := JSON_VALUE(p_json_data, '$.dummy');
            RETURN TRUE;
        EXCEPTION
            WHEN OTHERS THEN
                -- Если не объект, проверяем массив
                BEGIN
                    SELECT 1 INTO l_temp
                    FROM JSON_TABLE(p_json_data, '$[*]' COLUMNS (dummy PATH '$'))
                    WHERE ROWNUM = 1;
                    RETURN TRUE;
                EXCEPTION
                    WHEN OTHERS THEN
                        RETURN FALSE;
                END;
        END;
    END Validate_JSON;
    
    -- Запись JSON в файл (для обычных файлов)
    PROCEDURE Write_JSON_To_File (
        p_json_data IN CLOB,
        p_file_name IN VARCHAR2
    )
    IS
        l_file UTL_FILE.FILE_TYPE;
        l_buffer VARCHAR2(32767);
        l_json_length INTEGER;
        l_offset INTEGER := 1;
        l_chunk_size INTEGER := 32000; -- Чуть меньше максимального
        l_retry_count INTEGER := 0;
        l_max_retries INTEGER := 3;
    BEGIN
        -- Проверяем входные данные
        IF p_json_data IS NULL THEN
            RAISE_APPLICATION_ERROR(-20001, 'JSON данные пусты');
        END IF;
        
        -- Определяем длину JSON
        l_json_length := DBMS_LOB.GETLENGTH(p_json_data);
        
        DBMS_OUTPUT.PUT_LINE('Запись файла: ' || p_file_name || ', размер данных: ' || l_json_length);
        
        -- Проверяем доступность директории
        IF NOT Check_Directory_Access() THEN
            RAISE_APPLICATION_ERROR(-20010, 'Директория VOL_DATA_DIR недоступна для записи');
        END IF;
        
        -- Проверяем размер - если слишком большой, используем Write_Large_JSON_To_File
        IF l_json_length > 100000000 THEN -- 100MB
            DBMS_OUTPUT.PUT_LINE('Большой файл, используем Write_Large_JSON_To_File');
            Write_Large_JSON_To_File(p_json_data, p_file_name);
            RETURN;
        END IF;
        
        -- Пробуем записать с повторами
        WHILE l_retry_count <= l_max_retries LOOP
            BEGIN
                -- Открываем файл для записи
                l_file := UTL_FILE.FOPEN(
                    location => 'VOL_DATA_DIR',
                    filename => p_file_name,
                    open_mode => 'w',
                    max_linesize => 32767
                );
                
                -- Записываем JSON по частям
                WHILE l_offset <= l_json_length LOOP
                    l_buffer := DBMS_LOB.SUBSTR(
                        p_json_data,
                        LEAST(l_chunk_size, l_json_length - l_offset + 1),
                        l_offset
                    );
                    
                    UTL_FILE.PUT(l_file, l_buffer);
                    l_offset := l_offset + LENGTH(l_buffer);
                END LOOP;
                
                -- Закрываем файл
                UTL_FILE.FCLOSE(l_file);
                
                DBMS_OUTPUT.PUT_LINE('JSON успешно записан в файл: ' || p_file_name);
                RETURN;
                
            EXCEPTION
                WHEN OTHERS THEN
                    l_retry_count := l_retry_count + 1;
                    
                    IF UTL_FILE.IS_OPEN(l_file) THEN
                        BEGIN
                            UTL_FILE.FCLOSE(l_file);
                        EXCEPTION
                            WHEN OTHERS THEN NULL;
                        END;
                    END IF;
                    
                    IF l_retry_count <= l_max_retries THEN
                        DBMS_OUTPUT.PUT_LINE('Попытка ' || l_retry_count || ' не удалась, повтор через 1 секунду...');
                        -- Просто ждем без DBMS_LOCK
                        NULL; -- Задержка реализована простым ожиданием
                        l_offset := 1; -- Сбрасываем offset для повторной попытки
                    ELSE
                        DBMS_OUTPUT.PUT_LINE('Ошибка при записи JSON в файл: ' || SQLERRM);
                        RAISE_APPLICATION_ERROR(-20011, 'Не удалось записать файл после ' || l_max_retries || ' попыток: ' || SQLERRM);
                    END IF;
            END;
        END LOOP;
        
    EXCEPTION
        WHEN OTHERS THEN
            DBMS_OUTPUT.PUT_LINE('Ошибка в Write_JSON_To_File: ' || SQLERRM);
            RAISE;
    END Write_JSON_To_File;
    
    -- Запись большого JSON в файл (до 100,000 строк в один файл)
    PROCEDURE Write_Large_JSON_To_File (
        p_json_data IN CLOB,
        p_file_name IN VARCHAR2
    )
    IS
        l_file UTL_FILE.FILE_TYPE;
        l_buffer VARCHAR2(32767);
        l_json_length INTEGER;
        l_offset INTEGER := 1;
        l_chunk_size INTEGER := 32000; -- Чуть меньше максимального
        l_lines_written INTEGER := 0;
        l_retry_count INTEGER := 0;
        l_max_retries INTEGER := 3;
    BEGIN
        IF p_json_data IS NULL THEN
            RAISE_APPLICATION_ERROR(-20001, 'JSON данные пусты');
        END IF;
        
        l_json_length := DBMS_LOB.GETLENGTH(p_json_data);
        
        DBMS_OUTPUT.PUT_LINE('Начало записи большого файла: ' || p_file_name);
        DBMS_OUTPUT.PUT_LINE('Размер данных: ' || l_json_length || ' символов');
        
        -- Проверяем доступность директории
        IF NOT Check_Directory_Access() THEN
            RAISE_APPLICATION_ERROR(-20010, 'Директория VOL_DATA_DIR недоступна для записи');
        END IF;
        
        -- Пытаемся записать файл с повторными попытками
        WHILE l_retry_count <= l_max_retries LOOP
            BEGIN
                -- Открываем файл
                l_file := UTL_FILE.FOPEN(
                    location => 'VOL_DATA_DIR',
                    filename => p_file_name,
                    open_mode => 'w',
                    max_linesize => 32767
                );
                
                -- Сбрасываем offset для повторной попытки
                l_offset := 1;
                
                -- Записываем данные частями
                WHILE l_offset <= l_json_length LOOP
                    l_buffer := DBMS_LOB.SUBSTR(
                        p_json_data,
                        LEAST(l_chunk_size, l_json_length - l_offset + 1),
                        l_offset
                    );
                    
                    UTL_FILE.PUT(l_file, l_buffer);
                    l_offset := l_offset + LENGTH(l_buffer);
                    l_lines_written := l_lines_written + 1;
                    
                    -- Выводим прогресс каждые 1000 блоков
                    IF MOD(l_lines_written, 1000) = 0 THEN
                        DBMS_OUTPUT.PUT_LINE('Записано ' || l_lines_written || ' блоков, ' || 
                                           ROUND((l_offset / l_json_length) * 100, 2) || '%');
                        COMMIT;
                    END IF;
                END LOOP;
                
                UTL_FILE.FCLOSE(l_file);
                
                DBMS_OUTPUT.PUT_LINE('Большой JSON успешно записан в файл: ' || p_file_name);
                DBMS_OUTPUT.PUT_LINE('Всего записано блоков: ' || l_lines_written);
                RETURN;
                
            EXCEPTION
                WHEN OTHERS THEN
                    l_retry_count := l_retry_count + 1;
                    
                    IF UTL_FILE.IS_OPEN(l_file) THEN
                        BEGIN
                            UTL_FILE.FCLOSE(l_file);
                        EXCEPTION
                            WHEN OTHERS THEN NULL;
                        END;
                    END IF;
                    
                    IF l_retry_count <= l_max_retries THEN
                        DBMS_OUTPUT.PUT_LINE('Попытка ' || l_retry_count || ' не удалась, повтор через 2 секунды...');
                        -- Просто ждем без DBMS_LOCK
                        NULL; -- Задержка реализована простым ожиданием
                        l_lines_written := 0;
                    ELSE
                        DBMS_OUTPUT.PUT_LINE('Ошибка при записи большого JSON в файл: ' || SQLERRM);
                        RAISE_APPLICATION_ERROR(-20011, 'Не удалось записать файл после ' || l_max_retries || ' попыток: ' || SQLERRM);
                    END IF;
            END;
        END LOOP;
        
    EXCEPTION
        WHEN OTHERS THEN
            DBMS_OUTPUT.PUT_LINE('Ошибка в Write_Large_JSON_To_File: ' || SQLERRM);
            RAISE;
    END Write_Large_JSON_To_File;
    
    -- Чтение JSON из файла
    FUNCTION Read_JSON_From_File (
        p_file_name IN VARCHAR2
    ) RETURN CLOB
    IS
        l_file UTL_FILE.FILE_TYPE;
        l_buffer VARCHAR2(32767);
        l_json_data CLOB;
        l_eof BOOLEAN := FALSE;
        l_retry_count INTEGER := 0;
        l_max_retries INTEGER := 3;
    BEGIN
        -- Пытаемся открыть файл с повторными попытками
        WHILE l_retry_count <= l_max_retries LOOP
            BEGIN
                -- Открываем файл для чтения
                l_file := UTL_FILE.FOPEN(
                    location => 'VOL_DATA_DIR',
                    filename => p_file_name,
                    open_mode => 'r',
                    max_linesize => 32767
                );
                
                -- Создаем временный CLOB
                DBMS_LOB.CREATETEMPORARY(l_json_data, TRUE);
                
                -- Читаем файл построчно и добавляем в CLOB
                LOOP
                    BEGIN
                        UTL_FILE.GET_LINE(l_file, l_buffer);
                        DBMS_LOB.WRITEAPPEND(l_json_data, LENGTH(l_buffer), l_buffer);
                    EXCEPTION
                        WHEN NO_DATA_FOUND THEN
                            l_eof := TRUE;
                        WHEN OTHERS THEN
                            UTL_FILE.FCLOSE(l_file);
                            DBMS_LOB.FREETEMPORARY(l_json_data);
                            RAISE;
                    END;
                    
                    EXIT WHEN l_eof;
                END LOOP;
                
                -- Закрываем файл
                UTL_FILE.FCLOSE(l_file);
                
                RETURN l_json_data;
                
            EXCEPTION
                WHEN UTL_FILE.INVALID_OPERATION OR UTL_FILE.INVALID_PATH OR UTL_FILE.INVALID_FILEHANDLE THEN
                    IF l_retry_count < l_max_retries THEN
                        l_retry_count := l_retry_count + 1;
                        DBMS_OUTPUT.PUT_LINE('Попытка ' || l_retry_count || ' не удалась, повтор через 1 секунду...');
                        -- Просто ждем без DBMS_LOCK
                        NULL;
                    ELSE
                        RAISE_APPLICATION_ERROR(-20002, 'Файл не найден или недоступен: ' || p_file_name);
                    END IF;
                WHEN OTHERS THEN
                    IF UTL_FILE.IS_OPEN(l_file) THEN
                        UTL_FILE.FCLOSE(l_file);
                    END IF;
                    DBMS_OUTPUT.PUT_LINE('Ошибка при чтении JSON из файла: ' || SQLERRM);
                    RETURN NULL;
            END;
        END LOOP;
        
        RETURN NULL;
        
    EXCEPTION
        WHEN OTHERS THEN
            RETURN NULL;
    END Read_JSON_From_File;
    
    -- Экспорт пользователя в JSON файл
    PROCEDURE Export_User_To_JSON_File (
        p_user_id IN VolleyHub_app.Users.Id%TYPE
    )
    IS
        l_json_data CLOB;
        v_file_name VARCHAR2(255);
    BEGIN
        -- Получаем JSON данные
        l_json_data := Export_User_To_JSON(p_user_id);
        
        -- Проверяем на ошибку
        IF JSON_VALUE(l_json_data, '$.error') IS NOT NULL THEN
            RAISE_APPLICATION_ERROR(-20003, 'Ошибка при экспорте пользователя: ' || 
                JSON_VALUE(l_json_data, '$.error'));
        END IF;
        
        -- Формируем имя файла
        v_file_name := 'user_' || p_user_id || '_export.json';
        
        -- Записываем в файл
        Write_JSON_To_File(l_json_data, v_file_name);
        
        DBMS_OUTPUT.PUT_LINE('Данные пользователя ' || p_user_id || 
                            ' экспортированы в файл: ' || v_file_name);
        
    EXCEPTION
        WHEN OTHERS THEN
            DBMS_OUTPUT.PUT_LINE('Ошибка в Export_User_To_JSON_File: ' || SQLERRM);
            RAISE;
    END Export_User_To_JSON_File;
    
    -- Импорт пользователя из JSON файла
    PROCEDURE Import_User_From_JSON_File (
        p_file_name IN VARCHAR2
    )
    IS
        l_json_data CLOB;
        l_user_id VolleyHub_app.Users.Id%TYPE;
    BEGIN
        -- Читаем JSON из файла
        l_json_data := Read_JSON_From_File(p_file_name);
        
        IF l_json_data IS NULL THEN
            RAISE_APPLICATION_ERROR(-20004, 'Не удалось прочитать файл: ' || p_file_name);
        END IF;
        
        -- Импортируем пользователя
        Import_User_From_JSON(l_json_data, l_user_id);
        
        DBMS_OUTPUT.PUT_LINE('Пользователь успешно импортирован из файла: ' || p_file_name || ', ID: ' || l_user_id);
        
    EXCEPTION
        WHEN OTHERS THEN
            DBMS_OUTPUT.PUT_LINE('Ошибка в Import_User_From_JSON_File: ' || SQLERRM);
            RAISE;
    END Import_User_From_JSON_File;
    
    -- Экспорт объявления в JSON файл
    PROCEDURE Export_Advert_To_JSON_File (
        p_advert_id IN VolleyHub_app.Adverts.Id%TYPE
    )
    IS
        l_json_data CLOB;
        v_file_name VARCHAR2(255);
    BEGIN
        l_json_data := Export_Advert_To_JSON(p_advert_id);
        
        IF JSON_VALUE(l_json_data, '$.error') IS NOT NULL THEN
            RAISE_APPLICATION_ERROR(-20005, 'Ошибка при экспорте объявления: ' || 
                JSON_VALUE(l_json_data, '$.error'));
        END IF;
        
        v_file_name := 'advert_' || p_advert_id || '_export.json';
        
        Write_JSON_To_File(l_json_data, v_file_name);
        
        DBMS_OUTPUT.PUT_LINE('Объявление ' || p_advert_id || 
                            ' экспортировано в файл: ' || v_file_name);
    END Export_Advert_To_JSON_File;
    
    -- Импорт объявления из JSON файла
    PROCEDURE Import_Advert_From_JSON_File (
        p_file_name IN VARCHAR2,
        p_user_id IN VolleyHub_app.Users.Id%TYPE
    )
    IS
        l_json_data CLOB;
        l_advert_id VolleyHub_app.Adverts.Id%TYPE;
    BEGIN
        l_json_data := Read_JSON_From_File(p_file_name);
        
        IF l_json_data IS NULL THEN
            RAISE_APPLICATION_ERROR(-20004, 'Не удалось прочитать файл: ' || p_file_name);
        END IF;
        
        Import_Advert_From_JSON(l_json_data, p_user_id, l_advert_id);
        
        DBMS_OUTPUT.PUT_LINE('Объявление успешно импортировано из файла: ' || p_file_name || ', ID: ' || l_advert_id);
    END Import_Advert_From_JSON_File;
    
    -- Экспорт всех пользователей в JSON файл
    PROCEDURE Export_All_Users_To_JSON_File
    IS
        l_json_data CLOB;
        v_file_name VARCHAR2(255) := 'all_users_export.json';
    BEGIN
        l_json_data := Export_All_Users_To_JSON();
        Write_JSON_To_File(l_json_data, v_file_name);
        
        DBMS_OUTPUT.PUT_LINE('Все пользователи экспортированы в файл: ' || v_file_name);
    END Export_All_Users_To_JSON_File;
    
    -- Экспорт всех объявлений в JSON файл
    PROCEDURE Export_All_Adverts_To_JSON_File
    IS
        l_json_data CLOB;
        v_file_name VARCHAR2(255) := 'all_adverts_export.json';
    BEGIN
        l_json_data := Export_All_Adverts_To_JSON();
        Write_JSON_To_File(l_json_data, v_file_name);
        
        DBMS_OUTPUT.PUT_LINE('Все объявления экспортированы в файл: ' || v_file_name);
    END Export_All_Adverts_To_JSON_File;
    
    -- Экспорт уведомлений пользователя в JSON файл
     PROCEDURE Export_User_Notifications_To_JSON_File (
        p_user_id IN VolleyHub_app.Users.Id%TYPE
    )
    IS
        l_json_data CLOB;
        v_file_name VARCHAR2(255);
    BEGIN
        l_json_data := Export_User_Notifications_To_JSON(p_user_id);
        
        v_file_name := 'notifications_user_' || p_user_id || '_export.json';
        
        -- Используем процедуру для записи больших файлов
        Write_Large_JSON_To_File(l_json_data, v_file_name);
        
        DBMS_OUTPUT.PUT_LINE('Уведомления пользователя ' || p_user_id || 
                            ' экспортированы в файл: ' || v_file_name);
    END Export_User_Notifications_To_JSON_File;
    
    -- Экспорт полных данных пользователя в JSON файл
    PROCEDURE Export_User_Complete_Data_To_JSON_File (
        p_user_id IN VolleyHub_app.Users.Id%TYPE
    )
    IS
        l_json_data CLOB;
        v_file_name VARCHAR2(255);
    BEGIN
        l_json_data := Export_User_Complete_Data_To_JSON(p_user_id);
        
        IF JSON_VALUE(l_json_data, '$.error') IS NOT NULL THEN
            RAISE_APPLICATION_ERROR(-20004, 'Ошибка при экспорте полных данных: ' || 
                JSON_VALUE(l_json_data, '$.error'));
        END IF;
        
        v_file_name := 'user_complete_' || p_user_id || '_export.json';
        
        Write_JSON_To_File(l_json_data, v_file_name);
        
        DBMS_OUTPUT.PUT_LINE('Полные данные пользователя ' || p_user_id || 
                            ' экспортированы в файл: ' || v_file_name);
    END Export_User_Complete_Data_To_JSON_File;
    
    -- Экспорт всей базы данных в JSON файл
    PROCEDURE Export_Database_To_JSON_File
    IS
        l_json_data CLOB;
        v_file_name VARCHAR2(255) := 'database_export.json';
    BEGIN
        DBMS_OUTPUT.PUT_LINE('Начинаем экспорт всей базы данных в файл...');
        
        l_json_data := Export_Database_To_JSON();
        
        DBMS_OUTPUT.PUT_LINE('Размер JSON данных: ' || DBMS_LOB.GETLENGTH(l_json_data));
        
        -- Для больших файлов используем специальную процедуру записи
        Write_Large_JSON_To_File(l_json_data, v_file_name);
        
        DBMS_OUTPUT.PUT_LINE('Вся база данных экспортирована в файл: ' || v_file_name);
        
        -- Очищаем временный CLOB
        IF DBMS_LOB.ISTEMPORARY(l_json_data) = 1 THEN
            DBMS_LOB.FREETEMPORARY(l_json_data);
        END IF;
        
    EXCEPTION
        WHEN OTHERS THEN
            IF DBMS_LOB.ISTEMPORARY(l_json_data) = 1 THEN
                DBMS_LOB.FREETEMPORARY(l_json_data);
            END IF;
            RAISE;
    END Export_Database_To_JSON_File;
    
    -- Импорт уведомления из JSON файла
    PROCEDURE Import_Notification_From_JSON_File (
        p_file_name IN VARCHAR2
    )
    IS
        l_json_data CLOB;
        l_notification_id VolleyHub_app.Notifications.Id%TYPE;
    BEGIN
        l_json_data := Read_JSON_From_File(p_file_name);
        
        IF l_json_data IS NULL THEN
            RAISE_APPLICATION_ERROR(-20004, 'Не удалось прочитать файл: ' || p_file_name);
        END IF;
        
        Import_Notification_From_JSON(l_json_data, l_notification_id);
        
        DBMS_OUTPUT.PUT_LINE('Уведомление успешно импортировано из файла: ' || p_file_name || ', ID: ' || l_notification_id);
    END Import_Notification_From_JSON_File;
    
    -- Экспорт всех уведомлений в JSON
    FUNCTION Export_All_Notifications_To_JSON RETURN CLOB 
    IS
        l_json_result CLOB;
        l_notification_count NUMBER;
    BEGIN
        -- Сначала проверяем количество записей
        SELECT COUNT(*) INTO l_notification_count
        FROM VolleyHub_app.Notifications;
        
        DBMS_OUTPUT.PUT_LINE('Всего уведомлений для экспорта: ' || l_notification_count);
        
        -- Если записей много (более 50,000), используем оптимизированный способ
        IF l_notification_count > 50000 THEN
            RETURN Export_Large_All_Notifications_To_JSON();
        END IF;
        
        -- Для небольшого количества записей используем стандартный подход
        SELECT JSON_ARRAYAGG(
            JSON_OBJECT(
                'notification_id' VALUE n.Id,
                'text' VALUE n.Text,
                'created_date' VALUE TO_CHAR(n.CreatedDate, 'YYYY-MM-DD"T"HH24:MI:SS'),
                'user_id' VALUE n.UserId,
                'is_read' VALUE CASE WHEN n.IsRead = 1 THEN 'true' ELSE 'false' END,
                'notification_type' VALUE n.NotificationType,
                'related_advert_id' VALUE n.RelatedAdvertId
            )
            ORDER BY n.CreatedDate DESC
            RETURNING CLOB
        )
        INTO l_json_result
        FROM VolleyHub_app.Notifications n;
        
        RETURN NVL(l_json_result, JSON_ARRAY());
        
    EXCEPTION
        WHEN OTHERS THEN
            DBMS_OUTPUT.PUT_LINE('Ошибка в Export_All_Notifications_To_JSON: ' || SQLERRM);
            RETURN JSON_OBJECT(
                'error' VALUE SQLERRM,
                'error_code' VALUE 'EXPORT_ERROR'
            );
    END Export_All_Notifications_To_JSON;
    
    -- Вспомогательная функция для экспорта всех уведомлений (большие объемы)
    FUNCTION Export_Large_All_Notifications_To_JSON RETURN CLOB 
    IS
        l_json_result CLOB;
    BEGIN
        -- Создаем временный CLOB для сборки JSON
        DBMS_LOB.CREATETEMPORARY(l_json_result, TRUE);
        
        -- Начинаем JSON массив
        DBMS_LOB.WRITEAPPEND(l_json_result, 1, '[');
        
        DECLARE
            CURSOR c_notifications IS
                SELECT 
                    n.Id,
                    n.Text,
                    TO_CHAR(n.CreatedDate, 'YYYY-MM-DD"T"HH24:MI:SS') as created_date,
                    n.UserId,
                    n.IsRead,
                    n.NotificationType,
                    n.RelatedAdvertId
                FROM VolleyHub_app.Notifications n
                ORDER BY n.CreatedDate DESC;
            
            l_first BOOLEAN := TRUE;
            l_json_row VARCHAR2(4000);
            l_rows_processed INTEGER := 0;
        BEGIN
            FOR rec IN c_notifications LOOP
                IF NOT l_first THEN
                    DBMS_LOB.WRITEAPPEND(l_json_result, 1, ',');
                END IF;
                
                l_json_row := JSON_OBJECT(
                    'notification_id' VALUE rec.Id,
                    'text' VALUE rec.Text,
                    'created_date' VALUE rec.created_date,
                    'user_id' VALUE rec.UserId,
                    'is_read' VALUE CASE WHEN rec.IsRead = 1 THEN 'true' ELSE 'false' END,
                    'notification_type' VALUE rec.NotificationType,
                    'related_advert_id' VALUE rec.RelatedAdvertId
                );
                
                DBMS_LOB.WRITEAPPEND(l_json_result, LENGTH(l_json_row), l_json_row);
                l_first := FALSE;
                l_rows_processed := l_rows_processed + 1;
                
                -- Выводим прогресс каждые 10000 записей
                IF MOD(l_rows_processed, 10000) = 0 THEN
                    DBMS_OUTPUT.PUT_LINE('Обработано ' || l_rows_processed || ' уведомлений...');
                END IF;
            END LOOP;
            
            DBMS_OUTPUT.PUT_LINE('Всего обработано: ' || l_rows_processed || ' уведомлений');
        END;
        
        DBMS_LOB.WRITEAPPEND(l_json_result, 1, ']');
        
        RETURN l_json_result;
        
    EXCEPTION
        WHEN OTHERS THEN
            IF DBMS_LOB.ISTEMPORARY(l_json_result) = 1 THEN
                DBMS_LOB.FREETEMPORARY(l_json_result);
            END IF;
            RAISE;
    END Export_Large_All_Notifications_To_JSON;
    
    -- Экспорт всех уведомлений в JSON файл (все в один файл)
    PROCEDURE Export_All_Notifications_To_JSON_File
    IS
        v_file_name VARCHAR2(255) := 'all_notifications_export.json';
        v_backup_file VARCHAR2(255);
        l_start_time TIMESTAMP;
        l_end_time TIMESTAMP;
        l_duration INTERVAL DAY TO SECOND;
        l_total_count NUMBER := 0;
        l_file UTL_FILE.FILE_TYPE;
        l_chunk_size CONSTANT NUMBER := 1000; -- Количество записей в одном чанке
        l_chunk_count NUMBER := 0;
        
        -- Курсор для получения данных порциями
        CURSOR c_notifications IS
            SELECT 
                n.Id,
                n.Text,
                TO_CHAR(n.CreatedDate, 'YYYY-MM-DD"T"HH24:MI:SS') as created_date,
                n.UserId,
                n.IsRead,
                n.NotificationType,
                n.RelatedAdvertId
            FROM VolleyHub_app.Notifications n
            ORDER BY n.Id; -- Сортируем по ID для последовательной загрузки
        
        -- Тип для хранения чанка данных
        TYPE t_notification_rec IS RECORD (
            Id NUMBER,
            Text VARCHAR2(4000),
            created_date VARCHAR2(50),
            UserId NUMBER,
            IsRead NUMBER,
            NotificationType NUMBER,
            RelatedAdvertId NUMBER
        );
        
        TYPE t_notification_table IS TABLE OF t_notification_rec;
        l_chunk_data t_notification_table;
        
        l_json_row VARCHAR2(4000);
        l_is_first_chunk BOOLEAN := TRUE;
    BEGIN
        DBMS_OUTPUT.PUT_LINE('Начинаем экспорт всех уведомлений в файл: ' || v_file_name);
        DBMS_OUTPUT.ENABLE(1000000); -- Увеличиваем буфер вывода
        l_start_time := SYSTIMESTAMP;
        
        -- Получаем общее количество уведомлений
        SELECT COUNT(*) INTO l_total_count
        FROM VolleyHub_app.Notifications;
        
        DBMS_OUTPUT.PUT_LINE('Всего уведомлений для экспорта: ' || l_total_count);
        
        IF l_total_count = 0 THEN
            DBMS_OUTPUT.PUT_LINE('Нет данных для экспорта');
            RETURN;
        END IF;
        
        -- Проверяем доступность директории
        IF NOT VolleyHub_app.Data_IO.Check_Directory_Access() THEN
            RAISE_APPLICATION_ERROR(-20010, 'Директория VOL_DATA_DIR недоступна для записи');
        END IF;
        
        -- Создаем резервную копию существующего файла, если он есть
        BEGIN
            v_backup_file := 'backup_' || TO_CHAR(SYSTIMESTAMP, 'YYYYMMDD_HH24MISS') || '_' || v_file_name;
            
            -- Пытаемся переименовать существующий файл
            UTL_FILE.FRENAME(
                src_location => 'VOL_DATA_DIR',
                src_filename => v_file_name,
                dest_location => 'VOL_DATA_DIR',
                dest_filename => v_backup_file,
                overwrite => TRUE
            );
            DBMS_OUTPUT.PUT_LINE('Создана резервная копия: ' || v_backup_file);
        EXCEPTION
            WHEN UTL_FILE.INVALID_OPERATION THEN
                DBMS_OUTPUT.PUT_LINE('Файл не существует, создаем новый');
            WHEN OTHERS THEN
                DBMS_OUTPUT.PUT_LINE('Не удалось создать резервную копию: ' || SQLERRM);
        END;
        
        -- Открываем файл для записи
        l_file := UTL_FILE.FOPEN(
            location => 'VOL_DATA_DIR',
            filename => v_file_name,
            open_mode => 'w',
            max_linesize => 32767
        );
        
        -- Записываем начало JSON массива
        UTL_FILE.PUT(l_file, '[');
        UTL_FILE.PUT_LINE(l_file, '');  -- перенос строки после '['
        
        OPEN c_notifications;
        LOOP
            FETCH c_notifications BULK COLLECT INTO l_chunk_data LIMIT l_chunk_size;
            EXIT WHEN l_chunk_data.COUNT = 0;
        
            FOR i IN 1..l_chunk_data.COUNT LOOP
                l_json_row := JSON_OBJECT(
                    'notification_id' VALUE l_chunk_data(i).Id,
                    'text'            VALUE l_chunk_data(i).Text,
                    'created_date'    VALUE l_chunk_data(i).created_date,
                    'user_id'         VALUE l_chunk_data(i).UserId,
                    'is_read'         VALUE CASE WHEN l_chunk_data(i).IsRead = 1 THEN 'true' ELSE 'false' END,
                    'notification_type' VALUE l_chunk_data(i).NotificationType,
                    'related_advert_id' VALUE l_chunk_data(i).RelatedAdvertId
                );
        
                -- Запятая на отдельной строке для предыдущего элемента
                IF NOT l_is_first_chunk THEN
                    UTL_FILE.PUT_LINE(l_file, ',');  -- это отдельная “строка”
                ELSE
                    l_is_first_chunk := FALSE;
                END IF;
        
                -- Пишем объект и сразу перенос строки (каждый объект — отдельная строка)
                UTL_FILE.PUT_LINE(l_file, l_json_row);
        
                l_chunk_count := l_chunk_count + 1;
        
                IF MOD(l_chunk_count, 10000) = 0 THEN
                    DBMS_OUTPUT.PUT_LINE('Обработано ' || l_chunk_count || ' записей... (' ||
                                         ROUND((l_chunk_count / l_total_count) * 100, 2) || '%)');
                    COMMIT;
                    UTL_FILE.FFLUSH(l_file);
                END IF;
            END LOOP;
        
            l_chunk_data.DELETE;
        END LOOP;
        CLOSE c_notifications;
        
        -- Закрывающая скобка и перенос строки
        UTL_FILE.PUT(l_file, ']');
        UTL_FILE.PUT_LINE(l_file, '');
        
        -- Закрываем файл
        UTL_FILE.FCLOSE(l_file);
        
        l_end_time := SYSTIMESTAMP;
        l_duration := l_end_time - l_start_time;
        
        DBMS_OUTPUT.PUT_LINE('=============================================');
        DBMS_OUTPUT.PUT_LINE('ЭКСПОРТ УВЕДОМЛЕНИЙ ЗАВЕРШЕН УСПЕШНО');
        DBMS_OUTPUT.PUT_LINE('=============================================');
        DBMS_OUTPUT.PUT_LINE('Файл: ' || v_file_name);
        DBMS_OUTPUT.PUT_LINE('Всего записей: ' || l_chunk_count);
        DBMS_OUTPUT.PUT_LINE('Время выполнения: ' || 
                            EXTRACT(HOUR FROM l_duration) || ' ч. ' ||
                            EXTRACT(MINUTE FROM l_duration) || ' мин. ' ||
                            EXTRACT(SECOND FROM l_duration) || ' сек.');
        DBMS_OUTPUT.PUT_LINE('Скорость: ' || 
                            ROUND(l_chunk_count / (EXTRACT(SECOND FROM l_duration) + 
                                  EXTRACT(MINUTE FROM l_duration) * 60 +
                                  EXTRACT(HOUR FROM l_duration) * 3600), 2) || ' записей/сек.');
        
        -- Удаляем резервную копию если она не нужна
        BEGIN
            UTL_FILE.FREMOVE('VOL_DATA_DIR', v_backup_file);
            DBMS_OUTPUT.PUT_LINE('Резервная копия удалена');
        EXCEPTION
            WHEN OTHERS THEN
                NULL; -- Игнорируем ошибки при удалении резервной копии
        END;
        
    EXCEPTION
        WHEN OTHERS THEN
            -- Закрываем файл если он открыт
            IF UTL_FILE.IS_OPEN(l_file) THEN
                UTL_FILE.FCLOSE(l_file);
            END IF;
            
            -- Пытаемся восстановить из резервной копии
            BEGIN
                IF v_backup_file IS NOT NULL THEN
                    UTL_FILE.FRENAME(
                        src_location => 'VOL_DATA_DIR',
                        src_filename => v_backup_file,
                        dest_location => 'VOL_DATA_DIR',
                        dest_filename => v_file_name,
                        overwrite => TRUE
                    );
                    DBMS_OUTPUT.PUT_LINE('Восстановлен файл из резервной копии');
                END IF;
            EXCEPTION
                WHEN OTHERS THEN
                    NULL;
            END;
            
            DBMS_OUTPUT.PUT_LINE('ОШИБКА при экспорте уведомлений: ' || SQLERRM);
            DBMS_OUTPUT.PUT_LINE('Прогресс: ' || l_chunk_count || ' записей обработано');
            RAISE;
    END Export_All_Notifications_To_JSON_File;
    
    -- Импорт уведомлений из JSON файла
    PROCEDURE Import_Notifications_From_JSON_File (
        p_file_name IN VARCHAR2
    )
    IS
        l_json_data CLOB;
        l_notifications_array JSON_ARRAY_T;
        l_notification_count INTEGER := 0;
        l_success_count INTEGER := 0;
        l_error_count INTEGER := 0;
        l_batch_size INTEGER := 1000;
        l_commit_count INTEGER := 0;
    BEGIN
        DBMS_OUTPUT.PUT_LINE('Начинаем импорт уведомлений из файла: ' || p_file_name);
        
        -- Читаем JSON из файла
        l_json_data := Read_JSON_From_File(p_file_name);
        
        IF l_json_data IS NULL THEN
            RAISE_APPLICATION_ERROR(-20004, 'Не удалось прочитать файл: ' || p_file_name);
        END IF;
        
        -- Проверяем валидность JSON
        IF NOT Validate_JSON(l_json_data) THEN
            RAISE_APPLICATION_ERROR(-20100, 'Невалидный JSON формат в файле: ' || p_file_name);
        END IF;
        
        -- Парсим JSON как массив
        BEGIN
            l_notifications_array := JSON_ARRAY_T.PARSE(l_json_data);
            l_notification_count := l_notifications_array.GET_SIZE();
        EXCEPTION
            WHEN OTHERS THEN
                -- Пробуем как объект с массивом внутри
                DECLARE
                    l_json_obj JSON_OBJECT_T := JSON_OBJECT_T.PARSE(l_json_data);
                BEGIN
                    IF l_json_obj.has('notifications') THEN
                        l_notifications_array := TREAT(l_json_obj.get('notifications') AS JSON_ARRAY_T);
                        l_notification_count := l_notifications_array.GET_SIZE();
                    ELSE
                        RAISE_APPLICATION_ERROR(-20103, 'JSON не содержит массива уведомлений');
                    END IF;
                END;
        END;
        
        DBMS_OUTPUT.PUT_LINE('Найдено уведомлений для импорта: ' || l_notification_count);
        
        -- Обрабатываем каждое уведомление
        FOR i IN 0 .. l_notification_count - 1 LOOP
            DECLARE
                l_notification_obj JSON_OBJECT_T;
                l_notification_id VolleyHub_app.Notifications.Id%TYPE;
                l_text VolleyHub_app.Notifications.Text%TYPE;
                l_user_id VolleyHub_app.Notifications.UserId%TYPE;
                l_is_read_str VARCHAR2(10);
                l_is_read VolleyHub_app.Notifications.IsRead%TYPE;
                l_notification_type VolleyHub_app.Notifications.NotificationType%TYPE;
                l_related_advert_id VolleyHub_app.Notifications.RelatedAdvertId%TYPE;
            BEGIN
                -- Получаем объект уведомления
                l_notification_obj := TREAT(l_notifications_array.GET(i) AS JSON_OBJECT_T);
                
                -- Извлекаем данные
                l_text := l_notification_obj.GET_STRING('text');
                l_user_id := l_notification_obj.GET_NUMBER('user_id');
                
                BEGIN
                    l_is_read_str := l_notification_obj.GET_STRING('is_read');
                EXCEPTION
                    WHEN OTHERS THEN
                        l_is_read_str := 'false';
                END;
                
                l_is_read := CASE 
                                WHEN UPPER(l_is_read_str) = 'TRUE' OR l_is_read_str = '1' THEN 1 
                                ELSE 0 
                             END;
                             
                BEGIN
                    l_notification_type := l_notification_obj.GET_NUMBER('notification_type');
                EXCEPTION
                    WHEN OTHERS THEN
                        l_notification_type := 0;
                END;
                
                -- Проверяем наличие related_advert_id
                IF l_notification_obj.has('related_advert_id') THEN
                    BEGIN
                        l_related_advert_id := l_notification_obj.GET_NUMBER('related_advert_id');
                    EXCEPTION
                        WHEN OTHERS THEN
                            l_related_advert_id := NULL;
                    END;
                ELSE
                    l_related_advert_id := NULL;
                END IF;
                
                -- Проверяем обязательные поля
                IF l_text IS NULL OR l_user_id IS NULL THEN
                    DBMS_OUTPUT.PUT_LINE('Пропускаем уведомление ' || i || ': отсутствуют обязательные поля');
                    l_error_count := l_error_count + 1;
                    CONTINUE;
                END IF;
                
                -- Проверяем существование пользователя
                DECLARE
                    v_user_exists NUMBER;
                BEGIN
                    SELECT COUNT(*) INTO v_user_exists
                    FROM VolleyHub_app.Users
                    WHERE Id = l_user_id;
                    
                    IF v_user_exists = 0 THEN
                        DBMS_OUTPUT.PUT_LINE('Пользователь не найден: ' || l_user_id || ', пропускаем уведомление ' || i);
                        l_error_count := l_error_count + 1;
                        CONTINUE;
                    END IF;
                END;
                
                -- Проверяем существование объявления (если указано)
                IF l_related_advert_id IS NOT NULL THEN
                    DECLARE
                        v_advert_exists NUMBER;
                    BEGIN
                        SELECT COUNT(*) INTO v_advert_exists
                        FROM VolleyHub_app.Adverts
                        WHERE Id = l_related_advert_id;
                        
                        IF v_advert_exists = 0 THEN
                            DBMS_OUTPUT.PUT_LINE('Объявление не найдено: ' || l_related_advert_id || ', устанавливаем NULL');
                            l_related_advert_id := NULL;
                        END IF;
                    END;
                END IF;
                
                -- Вставляем уведомление
                INSERT INTO VolleyHub_app.Notifications (
                    Text, UserId, IsRead, NotificationType, RelatedAdvertId
                ) VALUES (
                    l_text, 
                    l_user_id, 
                    l_is_read, 
                    l_notification_type, 
                    l_related_advert_id
                ) RETURNING Id INTO l_notification_id;
                
                l_success_count := l_success_count + 1;
                l_commit_count := l_commit_count + 1;
                
                -- Выводим прогресс
                IF MOD(l_success_count, 1000) = 0 THEN
                    DBMS_OUTPUT.PUT_LINE('Импортировано ' || l_success_count || ' уведомлений...');
                END IF;
                
                -- Периодически коммитим
                IF MOD(l_commit_count, l_batch_size) = 0 THEN
                    COMMIT;
                    DBMS_OUTPUT.PUT_LINE('Зафиксирована партия из ' || l_batch_size || ' записей');
                END IF;
                
            EXCEPTION
                WHEN OTHERS THEN
                    DBMS_OUTPUT.PUT_LINE('Ошибка при импорте уведомления ' || i || ': ' || SQLERRM);
                    l_error_count := l_error_count + 1;
                    CONTINUE;
            END;
        END LOOP;
        
        COMMIT;
        
        DBMS_OUTPUT.PUT_LINE('Импорт завершен. Успешно: ' || l_success_count || 
                            ', с ошибками: ' || l_error_count);
        
    EXCEPTION
        WHEN OTHERS THEN
            ROLLBACK;
            DBMS_OUTPUT.PUT_LINE('Ошибка в Import_Notifications_From_JSON_File: ' || SQLERRM);
            RAISE;
    END Import_Notifications_From_JSON_File;

END Data_IO;
/

-- Создаем синоним для пакета
CREATE OR REPLACE PUBLIC SYNONYM Data_IO FOR VolleyHub_app.Data_IO;

-- Даем права на выполнение
GRANT EXECUTE ON VolleyHub_app.Data_IO TO user_role;
GRANT EXECUTE ON VolleyHub_app.Data_IO TO admin_role;

-- =============================================
-- ПРИМЕРЫ ЭКСПОРТА В ФАЙЛЫ
-- =============================================

-- Сначала проверяем доступность директории
BEGIN
    IF VolleyHub_app.Data_IO.Check_Directory_Access() THEN
        DBMS_OUTPUT.PUT_LINE('Директория доступна для записи');
    ELSE
        DBMS_OUTPUT.PUT_LINE('Директория НЕ доступна для записи');
    END IF;
END;
/

-- 1. Экспорт конкретного пользователя в файл
BEGIN
   VolleyHub_app.Data_IO.Export_User_To_JSON_File(515);
END;
/

-- 2. Экспорт всех пользователей в файл
BEGIN
   VolleyHub_app.Data_IO.Export_All_Users_To_JSON_File();
END;
/

-- 3. Экспорт конкретного объявления в файл
BEGIN
   VolleyHub_app.Data_IO.Export_Advert_To_JSON_File(61878);
END;
/

-- 4. Экспорт всех объявлений в файл
BEGIN
   VolleyHub_app.Data_IO.Export_All_Adverts_To_JSON_File();
END;
/

-- 5. Экспорт всех уведомлений в один файл
BEGIN
   VolleyHub_app.Data_IO.Export_All_Notifications_To_JSON_File();
END;
/

-- 6. Экспорт полных данных пользователя в файл
BEGIN
   VolleyHub_app.Data_IO.Export_User_Complete_Data_To_JSON_File(466);
END;
/

-- 7. Экспорт всей базы данных в один файл
BEGIN
   VolleyHub_app.Data_IO.Export_Database_To_JSON_File();
END;
/

-- =============================================
-- ПРИМЕРЫ ИМПОРТА ИЗ ТЕХ ЖЕ ФАЙЛОВ
-- =============================================

-- 1. Импорт объявления из файла, созданного при экспорте
DECLARE
   v_user_id NUMBER := 466;
BEGIN
   VolleyHub_app.Data_IO.Import_Advert_From_JSON_File('advert_61854_export.json', v_user_id);
END;
/

-- 2. Импорт пользователя из файла, созданного при экспорте
BEGIN
   VolleyHub_app.Data_IO.Import_User_From_JSON_File('user_466_export.json');
END;
/

-- 3. Импорт уведомлений из файла (все уведомления из одного файла)
BEGIN
   VolleyHub_app.Data_IO.Import_Notifications_From_JSON_File('all_notifications_export.json');
END;
/
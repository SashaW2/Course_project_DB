SELECT * FROM USERS;
SELECT * FROM ADVERTS;
SELECT * FROM advertparticipants;
SELECT * FROM notifications;
SELECT * FROM advertsubscribers;

DELETE FROM USERS;
DELETE FROM advertparticipants;
DELETE FROM adverts;
DELETE FROM advertsubscribers;
DELETE FROM notifications;
commit;

SELECT COUNT(*) FROM NOTIFICATIONS;

-- Вставка 100.000 строк в таблицу Notifications
DECLARE
    v_random_number NUMBER;
BEGIN
    FOR i IN 1..100000 LOOP
        v_random_number := TRUNC(DBMS_RANDOM.VALUE(1000, 9999));
        
        VolleyHub_app.NotificationOperations.CreateNotification(
            p_user_id => 535,
            p_text => v_random_number,
            p_notification_type => MOD(v_random_number, 3),
            p_related_advert_id => null
        );
        
        IF MOD(i, 25000) = 0 THEN
            COMMIT;
        END IF;
    END LOOP;
    
    COMMIT;
END;
/
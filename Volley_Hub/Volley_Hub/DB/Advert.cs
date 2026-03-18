using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Volley_Hub.Services;

namespace Volley_Hub.DB
{
    [Table("ADVERTS", Schema = "VOLLEYHUB_APP")]
    public class Advert : INotifyPropertyChanged
    {
        private int _id;
        private string _address;
        private DateTime _eventDate;
        private DateTime _startTime;
        private DateTime _endTime;
        private GameLevel _gameLevel;
        private decimal _cost;
        private int _peopleCount;
        private string _description;
        private int _userId;
        private int _status;
        private bool _twoHourNotificationSent;
        private int _participantsCount; // ДОБАВЛЕНО: храним счетчик

        public Advert()
        {
            CreatedDate = DateTime.Now;
            TwoHourNotificationSent = false;
            Status = 0; // 0 = active
            _participantsCount = 0;
        }

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("ID")]
        public int Id
        {
            get => _id;
            set
            {
                _id = value;
                OnPropertyChanged();
            }
        }

        [Required]
        [MaxLength(400)]
        [Column("ADDRESS")]
        public string Address
        {
            get => _address;
            set
            {
                _address = value;
                OnPropertyChanged();
            }
        }

        [Required]
        [Column("EVENTDATE", TypeName = "date")]
        public DateTime EventDate
        {
            get => _eventDate;
            set
            {
                _eventDate = value;
                OnPropertyChanged();
            }
        }

        [Required]
        [Column("STARTTIME")]
        public DateTime StartTime
        {
            get => _startTime;
            set
            {
                _startTime = value;
                OnPropertyChanged();
            }
        }

        [Required]
        [Column("ENDTIME")]
        public DateTime EndTime
        {
            get => _endTime;
            set
            {
                _endTime = value;
                OnPropertyChanged();
            }
        }

        [Required]
        [Column("GAMELEVEL")]
        public GameLevel GameLevel
        {
            get => _gameLevel;
            set
            {
                _gameLevel = value;
                OnPropertyChanged();
            }
        }

        [Required]
        [Column("COST", TypeName = "decimal")]
        public decimal Cost
        {
            get => _cost;
            set
            {
                _cost = value;
                OnPropertyChanged();
            }
        }

        [Required]
        [Column("PEOPLECOUNT")]
        public int PeopleCount
        {
            get => _peopleCount;
            set
            {
                _peopleCount = value;
                OnPropertyChanged();
            }
        }

        [Column("DESCRIPTION")]
        public string Description
        {
            get => _description;
            set
            {
                _description = value;
                OnPropertyChanged();
            }
        }

        [Required]
        [Column("USERID")]
        [ForeignKey("User")]
        public int UserId
        {
            get => _userId;
            set
            {
                _userId = value;
                OnPropertyChanged();
            }
        }

        [Required]
        [Column("CREATEDDATE")]
        public DateTime CreatedDate { get; set; }

        [Required]
        [Column("TWOHOURNOTIFICATIONSENT")]
        public bool TwoHourNotificationSent
        {
            get => _twoHourNotificationSent;
            set
            {
                _twoHourNotificationSent = value;
                OnPropertyChanged();
            }
        }

        [Required]
        [Column("STATUS")]
        public int Status
        {
            get => _status;
            set
            {
                _status = value;
                OnPropertyChanged();
            }
        }

        // Навигационные свойства
        public virtual User User { get; set; }
        public virtual ICollection<AdvertParticipant> Participants { get; set; } = new List<AdvertParticipant>();
        public virtual ICollection<AdvertSubscriber> Subscribers { get; set; } = new List<AdvertSubscriber>();
        public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

        // Удобные свойства для WPF
        [NotMapped]
        public TimeSpan StartTimeSpan
        {
            get => StartTime.TimeOfDay;
            set => StartTime = StartTime.Date.Add(value);
        }

        [NotMapped]
        public TimeSpan EndTimeSpan
        {
            get => EndTime.TimeOfDay;
            set => EndTime = EndTime.Date.Add(value);
        }

        // Для обратной совместимости (если в коде используется Date)
        [NotMapped]
        public DateTime Date
        {
            get => EventDate;
            set => EventDate = value;
        }

        // Для обратной совместимости (если в коде используется ParticipatingUserIds)
        [NotMapped]
        public string ParticipatingUserIds
        {
            get
            {
                if (Participants == null || !Participants.Any())
                    return "";

                return string.Join(",", Participants
                    .Where(p => p.JoinStatus == 1)
                    .Select(p => p.UserId.ToString()));
            }
            set
            {
                // Игнорируем setter для обратной совместимости
            }
        }

        [NotMapped]
        public string SubscribedUserIds
        {
            get
            {
                if (Subscribers == null || !Subscribers.Any())
                    return "";

                return string.Join(",", Subscribers.Select(s => s.UserId.ToString()));
            }
            set
            {
                // Игнорируем setter для обратной совместимости
            }
        }

        [NotMapped]
        public TimeSpan StartTimeAsTimeSpan
        {
            get => StartTime.TimeOfDay;
            set => StartTime = StartTime.Date.Add(value);
        }

        [NotMapped]
        public TimeSpan EndTimeAsTimeSpan
        {
            get => EndTime.TimeOfDay;
            set => EndTime = EndTime.Date.Add(value);
        }

        [NotMapped]
        public DateTime EventDateTime
        {
            get => EventDate.Date.Add(StartTime.TimeOfDay);
        }

        public void SetStartTime(TimeSpan time)
        {
            StartTime = StartTime.Date.Add(time);
        }

        public void SetEndTime(TimeSpan time)
        {
            EndTime = EndTime.Date.Add(time);
        }

        // Вычисляемое свойство количества участников - ИСПРАВЛЕНО!
        [NotMapped]
        public int ParticipantsCount
        {
            get => _participantsCount; // Возвращаем сохраненное значение
            set
            {
                if (_participantsCount != value)
                {
                    _participantsCount = value;
                    OnPropertyChanged();
                }
            }
        }

        [NotMapped]
        public string StartTimeFormatted
        {
            get => StartTime.ToString("HH:mm");
            set
            {
                if (TimeSpan.TryParse(value, out var timeSpan))
                {
                    StartTime = StartTime.Date.Add(timeSpan);
                }
            }
        }

        [NotMapped]
        public string EndTimeFormatted
        {
            get => EndTime.ToString("HH:mm");
            set
            {
                if (TimeSpan.TryParse(value, out var timeSpan))
                {
                    EndTime = EndTime.Date.Add(timeSpan);
                }
            }
        }

        [NotMapped]
        public string StartTime24Hour => StartTime.ToString("HH:mm");
        [NotMapped]
        public string EndTime24Hour => EndTime.ToString("HH:mm");

        public bool IsCreator(int userId) => UserId == userId;

        // Метод для обновления UI - должен вызываться после изменений через репозиторий
        public void UpdateParticipantsCount()
        {
            OnPropertyChanged(nameof(ParticipantsCount));
        }

        // Метод для обновления коллекции участников (только для UI)
        public void UpdateParticipantsList(ICollection<AdvertParticipant> participants)
        {
            Participants = participants;
            OnPropertyChanged(nameof(Participants));
            // Обновляем счетчик на основе коллекции
            ParticipantsCount = participants?.Count(p => p.JoinStatus == 1) ?? 0;
        }

        // Метод для обновления коллекции подписчиков (только для UI)
        public void UpdateSubscribersList(ICollection<AdvertSubscriber> subscribers)
        {
            Subscribers = subscribers;
            OnPropertyChanged(nameof(Subscribers));
        }

        public void ForceUpdateParticipants()
        {
            OnPropertyChanged(nameof(ParticipantsCount));
            OnPropertyChanged(nameof(Participants));
        }

        public async Task<int> GetActualParticipantsCountAsync()
        {
            try
            {
                using (var context = new AppDbContext())
                using (var repo = new AdvertParticipantRepository(context))
                {
                    var count = await repo.GetParticipantsCountByAdvertIdAsync(this.Id);
                    this.ParticipantsCount = count;
                    return count;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка получения счетчика для advert {Id}: {ex.Message}");
                return 0;
            }
        }

        public async Task RefreshParticipantsCountAsync()
        {
            try
            {
                using (var context = new AppDbContext())
                using (var repo = new AdvertParticipantRepository(context))
                {
                    var count = await repo.GetParticipantsCountByAdvertIdAsync(this.Id);
                    this.ParticipantsCount = count;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка обновления счетчика для advert {Id}: {ex.Message}");
            }
        }

        // ДОБАВЛЕНО: Простой метод для установки счетчика
        public void SetParticipantsCount(int count)
        {
            ParticipantsCount = count;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
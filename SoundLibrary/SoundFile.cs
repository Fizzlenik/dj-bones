using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Windows.UI.Xaml.Controls;
using Windows.Storage;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Media;

namespace SoundLibrary
{
    public class SoundFile : INotifyPropertyChanged
    {
        const string EndMarkerText = "This is the end";
        const string DurationFormattingString = @"hh\:mm\:ss\.ff";

        private bool readyToPlayFile = false;

        [System.Xml.Serialization.XmlIgnoreAttribute]
        public bool ReadyToPlayFile
        {
            get
            {
                return (this.readyToPlayFile);
            }

            set
            {
                this.readyToPlayFile = value;
                NotifyPropertyChanged();
            }
        }

        private bool readyToLoadFile = false;

        [System.Xml.Serialization.XmlIgnoreAttribute]
        public bool ReadyToLoadFile
        {
            get
            {
                return (this.readyToLoadFile);
            }
        }

        private Visibility editModeVisibility;
        
        [System.Xml.Serialization.XmlIgnoreAttribute]
        public Visibility EditModeVisibility 
        { 
            get
            {
                return(this.editModeVisibility);
            }

            set
            {
                if(value != this.editModeVisibility)
                {
                    this.editModeVisibility = value;
                    NotifyPropertyChanged();
                }
            }
        }

        private Visibility deleteModeVisibility;

        [System.Xml.Serialization.XmlIgnoreAttribute]
        public Visibility DeleteModeVisibility
        {
            get
            {
                return (this.deleteModeVisibility);
            }

            set
            {
                if (value != this.deleteModeVisibility)
                {
                    this.deleteModeVisibility = value;
                    NotifyPropertyChanged();
                }
            }
        }

        private double currentPlayPosition;
        
        [System.Xml.Serialization.XmlIgnoreAttribute]
        public double CurrentPlayPosition
        {
            get
            {
                return (this.currentPlayPosition);
            }

            set
            {
                if (value != this.currentPlayPosition)
                {
                    this.currentPlayPosition = value;
                    NotifyPropertyChanged();
                    NotifyPropertyChanged("CurrentPlayPositionTimeSpan");
                    NotifyPropertyChanged("CurrentPlayPositionString");
                }
            }
        }

        [System.Xml.Serialization.XmlIgnoreAttribute]
        public TimeSpan CurrentPlayPositionTimeSpan
        {
            get
            {
                return (TimeSpan.FromSeconds(CurrentPlayPosition));
            }
        }

        [System.Xml.Serialization.XmlIgnoreAttribute]
        public string CurrentPlayPositionString
        {
            get
            {
                return (CurrentPlayPositionTimeSpan.ToString(DurationFormattingString));
            }
        }

        private string uniqueId;
        public string UniqueId 
        {
            get
            {
                return this.uniqueId;
            } 
            set 
            {
                if (value != uniqueId)
                {
                    this.uniqueId = value;
                    NotifyPropertyChanged();
                }
            } 
        }

        private string title;
        public string Title 
        { 
            get
            {
                return (this.title);
            }

            set
            {
                if(value != this.title)
                {
                    this.title = value;
                    NotifyPropertyChanged();
                }
            }
        }

        private bool pauseOnTap;
        [System.Xml.Serialization.XmlIgnoreAttribute]
        public bool PauseOnTap
        {
            get
            {
                return (this.pauseOnTap);
            }

            set
            {
                if (value != this.pauseOnTap)
                {
                    this.pauseOnTap = value;
                    NotifyPropertyChanged();
                }
            }
        }

        private string sourceFilePath;
        public string SourceFilePath 
        { 
            get
            {
                return (this.sourceFilePath);
            }
            
            set
            {
                if(value != this.sourceFilePath)
                {
                    this.sourceFilePath = value;
                    NotifyPropertyChanged();
                }
            }
        }

        [System.Xml.Serialization.XmlIgnoreAttribute]
        public StorageFile SourceFile { get; set; }

        private double startSeconds;
        public double StartSeconds
        {
            get 
            {
                return (this.startSeconds);
            }

            set
            {
                if (value != this.startSeconds)
                {
                    this.startSeconds = value;
                    NotifyPropertyChanged();
                    NotifyPropertyChanged("StartSecondsTimeSpan");
                    NotifyPropertyChanged("StartSecondsString");
                    NotifyPropertyChanged("SoundDuration");
                    NotifyPropertyChanged("SoundDurationTimeSpan");
                }
            }
        }

        [System.Xml.Serialization.XmlIgnoreAttribute]
        public TimeSpan StartSecondsTimeSpan
        {
            get
            {
                return (TimeSpan.FromSeconds(this.startSeconds));
            }
        }

        [System.Xml.Serialization.XmlIgnoreAttribute]
        public String StartSecondsString
        {
            get
            {
                return (this.StartSecondsTimeSpan.ToString(DurationFormattingString));
            }
        }

        private double endSeconds;
        public double EndSeconds 
        {
            get
            {
                return (this.endSeconds);
            }

            set
            {
                if (value != this.endSeconds)
                {
                    this.endSeconds = value;
                    NotifyPropertyChanged();
                    NotifyPropertyChanged("EndSecondsTimeSpan");
                    NotifyPropertyChanged("EndSecondsString");
                    NotifyPropertyChanged("SoundDuration");
                    NotifyPropertyChanged("SoundDurationTimeSpan");
                }
            }
        }

        [System.Xml.Serialization.XmlIgnoreAttribute]
        public TimeSpan EndSecondsTimeSpan
        {
            get
            {
                return (TimeSpan.FromSeconds(this.endSeconds));
            }
        }

        [System.Xml.Serialization.XmlIgnoreAttribute]
        public String EndSecondsString
        {
            get
            {
                return (this.EndSecondsTimeSpan.ToString(DurationFormattingString));
            }
        }

        private double soundDuration;
        [System.Xml.Serialization.XmlIgnoreAttribute]
        public double SoundDuration
        {
            get
            {
                return (this.EndSeconds - this.StartSeconds);
            }
        }

        [System.Xml.Serialization.XmlIgnoreAttribute]
        public TimeSpan SoundDurationTimeSpan
        {
            get
            {
                return (TimeSpan.FromSeconds(this.soundDuration));
            }
        }

        private string groupId;
        public string GroupId 
        { 
            get
            {
                return (this.groupId);
            }

            set
            {
                if(value != this.groupId)
                {
                    this.groupId = value;
                    NotifyPropertyChanged();
                }
            }
        }

        private SoundGroup group;

        [System.Xml.Serialization.XmlIgnoreAttribute]
        public SoundGroup Group
        {
            get { return this.group; }
            set 
            {
                if(value != this.group)
                { 
                    this.group = value;
                    NotifyPropertyChanged();
                }
            }
        }


        public event PropertyChangedEventHandler PropertyChanged;

        // This method is called by the Set accessor of each property. 
        // The CallerMemberName attribute that is applied to the optional propertyName 
        // parameter causes the property name of the caller to be substituted as an argument. 
        private void NotifyPropertyChanged([CallerMemberName] String propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public override string ToString()
        {
            return this.Title;
        }

        public event EventHandler ReadyToSave;

        protected virtual void OnReadyToSave(EventArgs e)
        {
            ReadyToSave?.Invoke(this, e);
        }


        public event EventHandler ReadyToLoad;

        protected virtual void OnReadyToLoad(EventArgs e)
        {
            this.readyToLoadFile = true;
            ReadyToLoad?.Invoke(this, e);
        }

        public event EventHandler Stop;

        protected virtual void OnStop(EventArgs e)
        {
            Stop?.Invoke(this, e);
        }

        public event EventHandler Pause;

        protected virtual void OnPause(EventArgs e)
        {
            Pause?.Invoke(this, e);
        }

        public event EventHandler PlayFromStart;

        protected virtual void OnPlayFromStart(EventArgs e)
        {
            PlayFromStart?.Invoke(this, e);
        }

        public event EventHandler PlayFromCurrentPosition;

        protected virtual void OnPlayFromCurrentPosition(EventArgs e)
        {
            PlayFromCurrentPosition?.Invoke(this, e);
        }

        public SoundFile()
        {
            this.uniqueId = "";
            this.title = "Default Sound Title";
            this.editModeVisibility = Visibility.Collapsed;
            this.deleteModeVisibility = Visibility.Collapsed;
            this.currentPlayPosition = 0;
            this.soundDuration = 1.0;
            this.pauseOnTap = true;
        }

        public SoundFile(String uniqueId, String title, SoundGroup group, StorageFile file, double startSeconds, double endSeconds)
        {
            this.uniqueId = uniqueId;
            this.title = title;
            this.group = group;

            if(this.group != null)
            { 
                this.groupId = this.group.UniqueId;
            }

            SourceFile = file;
            if(file != null)
            { 
                SourceFilePath = file.Path;
            }

            this.EditModeVisibility = Visibility.Collapsed;
            this.DeleteModeVisibility = Visibility.Collapsed;
            this.pauseOnTap = true;

            this.currentPlayPosition = 0;
            this.soundDuration = 1.0;
            this.startSeconds = startSeconds;
            this.endSeconds = endSeconds;
        }

        public void LoadSound()
        {
            EventArgs e = new EventArgs();
            OnReadyToLoad(e);
        }

        public void ReadyToSaveSound()
        {
            EventArgs e = new EventArgs();
            OnReadyToSave(e);
        }

        public bool AmIRegisteredToSave(object whoAmI)
        {
            bool registered = false;
            if (ReadyToSave != null)
            {
                Delegate[] invocationList = ReadyToSave.GetInvocationList();
                foreach (Delegate d in invocationList)
                {
                    if(whoAmI == d.Target)
                    {
                        registered = true;
                        break;
                    }
                }
            }

            return (registered);
        }

        public void PlaySoundFromStart()
        {
            EventArgs e = new EventArgs();
            OnPlayFromStart(e);
        }
        public void PlaySoundFromCurrentPosition()
        {
            EventArgs e = new EventArgs();
            OnPlayFromCurrentPosition(e);
        }

        public void StopSound()
        {
            EventArgs e = new EventArgs();
            OnStop(e);
        }

        public void PauseSound()
        {
            EventArgs e = new EventArgs();
            OnPause(e);
        }

        public void EnableEditMode()
        {
            this.DeleteModeVisibility = Windows.UI.Xaml.Visibility.Visible;
            this.EditModeVisibility = Windows.UI.Xaml.Visibility.Visible;
            
        }

        public void DisableEditMode()
        {
            this.DeleteModeVisibility = Windows.UI.Xaml.Visibility.Collapsed;
            this.EditModeVisibility = Windows.UI.Xaml.Visibility.Collapsed;

        }

/*
        public void EnableDeleteMode()
        {
            //this.EditModeVisibility = Windows.UI.Xaml.Visibility.Collapsed;
            this.DeleteModeVisibility = Windows.UI.Xaml.Visibility.Visible;
        }

        public void EnableAddMode()
        {
            this.DeleteModeVisibility = Windows.UI.Xaml.Visibility.Collapsed;
            this.EditModeVisibility = Windows.UI.Xaml.Visibility.Collapsed;
        }
*/
    }
}

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using Windows.UI.Xaml;

namespace SoundLibrary
{
    public class SoundGroup : INotifyPropertyChanged
    {
        public SoundGroup()
        {
            this.ShowInGroupsList = true;
            this.Items = new ObservableCollection<SoundFile>();
            this.Items.CollectionChanged += Items_CollectionChanged;
            this.DeleteModeVisibility = Visibility.Collapsed;
            this.AddModeVisibility = Visibility.Visible;
            this.EditModeVisibility = Visibility.Collapsed;
            this.TitleVisibility = Visibility.Visible;
            this.OkayToSaveGroupName = false;
            this.MinDistanceToPlay = 0.0;
            this.MaxDistanceToPlay = 0.0;
            
        }

        public SoundGroup(String uniqueId, String title)
        {
            this.UniqueId = uniqueId;
            this.Title = title;
            this.ValidationTitle = title;
            this.Items = new ObservableCollection<SoundFile>();
            this.Items.CollectionChanged += Items_CollectionChanged;
            this.DeleteModeVisibility = Visibility.Collapsed;
            this.AddModeVisibility = Visibility.Visible;
            this.EditModeVisibility = Visibility.Collapsed;
            this.TitleVisibility = Visibility.Visible;
            this.OkayToSaveGroupName = false;
            this.MinDistanceToPlay = 0.0;
            this.MaxDistanceToPlay = 0.0;
        }

        public SoundGroup(String uniqueId, String title, double minDistance, double maxDistance)
        {
            this.UniqueId = uniqueId;
            this.Title = title;
            this.ValidationTitle = title;
            this.Items = new ObservableCollection<SoundFile>();
            this.Items.CollectionChanged += Items_CollectionChanged;
            this.DeleteModeVisibility = Visibility.Collapsed;
            this.AddModeVisibility = Visibility.Visible;
            this.EditModeVisibility = Visibility.Collapsed;
            this.TitleVisibility = Visibility.Visible;
            this.OkayToSaveGroupName = false;
            this.MinDistanceToPlay = minDistance;
            this.MaxDistanceToPlay = maxDistance;
        }

        public event EventHandler SoundRemoved;

        protected virtual void OnSoundRemoved(EventArgs e)
        {
            EventHandler handler = SoundRemoved;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        public bool AmIRegisteredForSoundRemoved(object whoAmI)
        {
            bool registered = false;
            if (SoundRemoved != null)
            {
                Delegate[] invocationList = SoundRemoved.GetInvocationList();
                foreach (Delegate d in invocationList)
                {
                    if (whoAmI == d.Target)
                    {
                        registered = true;
                        break;
                    }
                }
            }

            return (registered);
        }

        private void Items_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            if(e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Remove)
            {
                EventArgs args = new EventArgs();
                OnSoundRemoved(args);
            }
        }

        

        public string UniqueId { get; set; }

        private string title;

        public string Title 
        {
            get 
            { 
                return this.title; 
            }
            set 
            {
                if (value != this.title)
                {
                    this.title = value;
                    NotifyPropertyChanged();
                }
            }
        }

        private string validationTitle;

        public string ValidationTitle
        {
            get
            {
                return this.validationTitle;
            }
            set
            {
                if (value != this.validationTitle)
                {
                    this.validationTitle = value;
                    NotifyPropertyChanged();
                }
            }
        }

        private string groupNameErrorString;

        public string GroupNameErrorString
        {
            get
            {
                return this.groupNameErrorString;
            }
            set
            {
                if (value != this.groupNameErrorString)
                {
                    this.groupNameErrorString = value;
                    NotifyPropertyChanged();
                }
            }
        }

        public bool ShowInGroupsList { get; set; }

        public ObservableCollection<SoundFile> Items { get; set; }

        public override string ToString()
        {
            return this.Title;
        }

        public bool HasItem(string uniqueId)
        {
            return (this.Items.Where((item) => item.UniqueId.Equals(uniqueId)).Count() > 0);
        }

        public SoundFile GetSoundById(string uniqueId)
        {
            // Simple linear search is acceptable for small data sets
            var matches = this.Items.Where((item) => item.UniqueId.Equals(uniqueId));
            if(matches != null)
            { 
                if (matches.Count() == 1) return matches.First();
            }
            return null;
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

        private Visibility addModeVisibility;

        [System.Xml.Serialization.XmlIgnoreAttribute]
        public Visibility AddModeVisibility
        {
            get
            {
                return (this.addModeVisibility);
            }

            set
            {
                if (value != this.addModeVisibility)
                {
                    this.addModeVisibility = value;
                    NotifyPropertyChanged();
                }
            }
        }

        private Visibility editModeVisibility;

        [System.Xml.Serialization.XmlIgnoreAttribute]
        public Visibility EditModeVisibility
        {
            get
            {
                return (this.editModeVisibility);
            }

            set
            {
                if (value != this.editModeVisibility)
                {
                    this.editModeVisibility = value;
                    NotifyPropertyChanged();
                }
            }
        }

        private Visibility titleVisibility;

        [System.Xml.Serialization.XmlIgnoreAttribute]
        public Visibility TitleVisibility
        {
            get
            {
                return (this.titleVisibility);
            }

            set
            {
                if (value != this.titleVisibility)
                {
                    this.titleVisibility = value;
                    NotifyPropertyChanged();
                }
            }
        }

        private bool okayToSaveGroupName;

        [System.Xml.Serialization.XmlIgnoreAttribute]
        public bool OkayToSaveGroupName
        {
            get
            {
                return (this.okayToSaveGroupName);
            }

            set
            {
                if (value != this.okayToSaveGroupName)
                {
                    this.okayToSaveGroupName = value;
                    NotifyPropertyChanged();
                }
            }
        }

        private double minDistanceToPlay;

        public double MinDistanceToPlay
        {
            get
            {
                return (this.minDistanceToPlay);
            }

            set
            {
                if (value != this.minDistanceToPlay)
                {
                    this.minDistanceToPlay = value;
                    NotifyPropertyChanged();
                }
            }
        }

        private double maxDistanceToPlay;

        public double MaxDistanceToPlay
        {
            get
            {
                return (this.maxDistanceToPlay);
            }

            set
            {
                if (value != this.maxDistanceToPlay)
                {
                    this.maxDistanceToPlay = value;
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
            if (PropertyChanged != null)
            {
                PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
            }
        }

        public void EnableEditMode()
        {
            this.AddModeVisibility = Windows.UI.Xaml.Visibility.Collapsed;
            this.TitleVisibility = Windows.UI.Xaml.Visibility.Collapsed;
            this.ValidationTitle = this.Title;

            this.DeleteModeVisibility = Windows.UI.Xaml.Visibility.Visible;
            this.EditModeVisibility = Windows.UI.Xaml.Visibility.Visible;

            foreach (SoundFile sf in this.Items)
            {
                sf.EnableEditMode();
            }
        }

        public void DisableEditMode()
        {
            this.DeleteModeVisibility = Windows.UI.Xaml.Visibility.Collapsed;
            this.EditModeVisibility = Windows.UI.Xaml.Visibility.Collapsed;
            this.AddModeVisibility = Windows.UI.Xaml.Visibility.Visible;
            this.TitleVisibility = Windows.UI.Xaml.Visibility.Visible;

            foreach (SoundFile sf in this.Items)
            {
                sf.DisableEditMode();
            }
        }

        public void EnableSamplerPadMode()
        {
            foreach (SoundFile sf in this.Items)
            {
                sf.PauseOnTap = false;
            }
        }
        public void EnablePauseOnTapMode()
        {
            foreach (SoundFile sf in this.Items)
            {
                sf.PauseOnTap = true;
            }
        }
    }
}

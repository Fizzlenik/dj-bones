using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Serialization;
using Windows.Storage;
using Windows.Storage.Provider;

namespace SoundLibrary
{
    /// <summary>
    /// Group data model.
    /// </summary>
        
    public class SoundGroupCollection : ObservableCollection<SoundGroup>{}

    /// <summary>
    /// Creates a collection of groups and items with content read from a static json file.
    /// 
    /// SampleDataSource initializes with data read from a static json file included in the 
    /// project.  This provides sample data at both design-time and run-time.
    /// </summary>
    [XmlRootAttribute("SoundsDataSource", Namespace = "SoundLibrary", IsNullable = false)]
    public sealed class SoundsDataSource : INotifyPropertyChanged
    {
        public const string DataSourceFileName = "Sound List.xml";
        public const string SoundtrackFileName = "Soundtrack.xml";
        public const string CombinedSoundsFileName = "Combined.xml";

        private SoundGroupCollection groups;
        private SoundGroupCollection soundtrack;
        public SoundGroupCollection Groups
        {
            get { return this.groups; }
        }

        public SoundGroupCollection Soundtrack
        {
            get { return this.soundtrack; }
        }

        private string consumerKey = "";
        private string consumerSecret = "";

        public String ConsumerKey
        {
            get { return this.consumerKey; }
            set
            {
                this.consumerKey = value;
                NotifyPropertyChanged();
            }
        }

        public String ConsumerSecret
        {
            get { return this.consumerSecret; }
            set
            {
                this.consumerSecret = value;
                NotifyPropertyChanged();
            }
        }

        private string accessToken = "";
        private string accessTokenSecret = "";

        public String AccessToken
        {
            get { return this.accessToken; }
            set
            {
                this.accessToken = value;
                NotifyPropertyChanged();
            }
        }

        public String AccessTokenSecret
        {
            get { return this.accessTokenSecret; }
            set
            {
                this.accessTokenSecret = value;
                NotifyPropertyChanged();
            }
        }


        public SoundsDataSource()
        {
            this.groups = new SoundGroupCollection();
            this.soundtrack = new SoundGroupCollection();
        }

        public event PropertyChangedEventHandler PropertyChanged;

        // This method is called by the Set accessor of each property. 
        // The CallerMemberName attribute that is applied to the optional propertyName 
        // parameter causes the property name of the caller to be substituted as an argument. 
        private void NotifyPropertyChanged([CallerMemberName] String propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public void EnableEditMode()
        {
            foreach (SoundGroup sg in this.Groups)
            {
                sg.EnableEditMode();
            }

            foreach (SoundGroup sg in this.Soundtrack)
            {
                // Only enable editing the items, not the group for the soundtrack
                foreach (SoundFile sf in sg.Items)
                {
                    sf.EnableEditMode();
                }
            }
        }

        public void DisableEditMode()
        {
            foreach (SoundGroup sg in this.Groups)
            {
                sg.DisableEditMode();
            }

            foreach (SoundGroup sg in this.Soundtrack)
            {
                // Only enable editing the items, not the group for the soundtrack
                foreach (SoundFile sf in sg.Items)
                {
                    sf.DisableEditMode();
                }
            }
        }

        public SoundGroup GetGroup(string uniqueId)
        {
            // Simple linear search is acceptable for small data sets
            var matches = this.Groups.Where((group) => group.UniqueId.Equals(uniqueId));
            if (matches.Count() == 1) return matches.First();
            return null;
        }

        public SoundFile GetItem(string uniqueId)
        {
            // Simple linear search is acceptable for small data sets
            var matches = this.Groups.SelectMany(group => group.Items).Where((item) => item.UniqueId.Equals(uniqueId));
            if (matches.Count() == 1) return matches.First();
            return null;
        }

        public SoundGroup GetSoundtrackGroup(string uniqueId)
        {
            // Simple linear search is acceptable for small data sets
            var matches = this.Soundtrack.Where((group) => group.UniqueId.Equals(uniqueId));
            if (matches.Count() == 1) return matches.First();
            return null;
        }

        public SoundFile GetSoundtrackItem(string uniqueId)
        {
            // Simple linear search is acceptable for small data sets
            var matches = this.Soundtrack.SelectMany(group => group.Items).Where((item) => item.UniqueId.Equals(uniqueId));
            if (matches.Count() == 1) return matches.First();
            return null;
        }

        public void ClearAllGroups()
        {
            if (this.Groups.Count > 0)
            { 
                this.Groups.Clear();
            }
            
        }

        public void ClearSoundtrack()
        {
            if(this.Soundtrack.Count > 0)
            { 
                this.Soundtrack.Clear();
            }
        }

        public void ResetGroupsToDefault()
        {
            ClearAllGroups();
            ClearSoundtrack();
            var group1 = new SoundGroup("Sounds", "Sounds", 0.0, 0.0);
            this.Groups.Add(group1);

            var soundtrack1 = new SoundGroup("Soundtrack", "Soundtrack", 0.0, 0.0);
            this.Soundtrack.Add(soundtrack1);
        }

        public async Task RestoreAllFileReferences()
        {
            foreach (SoundGroup g in this.Soundtrack)
            {
                foreach (SoundFile s in g.Items)
                {
                    // Fix up the group reference
                    s.Group = g;
                    // Fix up the file path reference.
                    try
                    {
                        StorageFile file = await StorageFile.GetFileFromPathAsync(s.SourceFilePath);
                        s.SourceFile = file;
                        s.LoadSound();
                    }
                    catch (FileNotFoundException)
                    {
                        s.SourceFile = null;
                    }
                }
            }

            // Fix up the references for each file
            foreach (SoundGroup g in this.Groups)
            {
                foreach (SoundFile s in g.Items)
                {
                    // Fix up the group reference
                    s.Group = g;
                    // Fix up the file path reference.
                    try
                    {
                        StorageFile file = await StorageFile.GetFileFromPathAsync(s.SourceFilePath);
                        s.SourceFile = file;
                        s.LoadSound();
                    }
                    catch (FileNotFoundException)
                    {
                        s.SourceFile = null;
                    }
                    catch (UnauthorizedAccessException)
                    {
                        s.SourceFile = null;
                    }
                }
            }
        }
    }
}
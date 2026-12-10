using SoundLibrary;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tweetinvi;
using Tweetinvi.Streaming;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

namespace DJ_Bones
{
    public sealed partial class MainPage : Page
    {
        private IFilteredStream twitterStream;
        
        public TwitterClient TwitterClient { get; set; }

        private void InitializeTwitter()
        {
            TwitterClient = new TwitterClient(this.monsterSoundsViewModel.ConsumerKey, this.monsterSoundsViewModel.ConsumerSecret, this.monsterSoundsViewModel.AccessToken, this.monsterSoundsViewModel.AccessTokenSecret);

            // Applies credentials for the current thread. If used for the first time, set up the ApplicationCredentials
            //Tweetinvi.Auth.SetUserCredentials(this.monsterSoundsViewModel.ConsumerKey, this.monsterSoundsViewModel.ConsumerSecret, this.monsterSoundsViewModel.AccessToken, this.monsterSoundsViewModel.AccessTokenSecret);

            // When a new thread is created, the default credentials will be the Application Credentials
            //Tweetinvi.Auth.ApplicationCredentials = new Tweetinvi.Models.TwitterCredentials(this.monsterSoundsViewModel.ConsumerKey, this.monsterSoundsViewModel.ConsumerSecret, this.monsterSoundsViewModel.AccessToken, this.monsterSoundsViewModel.AccessTokenSecret);

            twitterStream = TwitterClient.Streams.CreateFilteredStream();
            twitterStream.AddTrack("#monstersayswhat");
            twitterStream.MatchingTweetReceived += this.TweetIncoming;
        }

        private void SimulateTweetIncoming()
        {
            List<string> testHashtags = new List<string>();
            testHashtags.Add("monstersayswhat");
            testHashtags.Add("boo");
            testHashtags.Add("getout");
            Task t = Task.Factory.StartNew(() =>
            {
                SimulateTweetIncoming(this, testHashtags);
            });
            t.Wait();
        }

        public async void SimulateTweetIncoming(object sender, List<string> hashtags)
        {
            var uiDispatcher = Dispatcher;
            foreach (string hashtag in hashtags)
            {
                if (hashtag != "monstersayswhat" && hashtag != "getout")
                {
                    await uiDispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                    {
                        PlaySpookySoundFromTwitter(hashtag);
                    });
                }

                if (hashtag == "getout")
                {
                    await uiDispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                    {
                        if (spookyVideoPlayer.CurrentState != MediaElementState.Playing)
                        {
                            spookyVideoPlayer.Play();
                        }
                    });
                }
            }
        }

        public async void TweetIncoming(object sender, Tweetinvi.Events.MatchedTweetReceivedEventArgs args)
        {
            var uiDispatcher = Dispatcher;
            foreach (Tweetinvi.Models.Entities.IHashtagEntity hashtag in args.Tweet.Hashtags)
            {
                if (hashtag.Text != "monstersayswhat" && hashtag.Text != "getout")
                {
                    await uiDispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                    {
                        PlaySpookySoundFromTwitter(hashtag.Text);
                    });
                }

                if (hashtag.Text == "getout")
                {
                    await uiDispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                    {
                        if (spookyVideoPlayer.CurrentState != MediaElementState.Playing)
                        {
                            spookyVideoPlayer.Play();
                        }
                    });
                }
            }
        }

        private void PlaySpookySoundFromTwitter(string hashtag)
        {
            if (this.activeSoundState != MediaElementState.Playing)
            {
                // Check to see if we have waited long enough
                if (this.activeSoundState == MediaElementState.Stopped)
                {
                    TimeSpan howLong = DateTime.Now - this.lastSoundFinishedAt;
                    if (howLong.TotalSeconds < MAX_TWITTER_SOUND_PLAYING_FREQUENCY)
                    {
                        AudioStateTextBlock.Text = "Not enough time has passed... " + howLong.TotalSeconds.ToString() + " seconds since last sound.";
                        return;
                    }
                }

                SoundGroup twitterGroup = this.monsterSoundsViewModel.GetGroup("twitterSounds");
                SoundFile soundToPlay = twitterGroup.GetSoundById("Twitter" + hashtag);
                if (soundToPlay != null)
                {
                    if (soundToPlay.ReadyToPlayFile)
                    {
                        //AudioStateTextBlock.Text = "Group: " + twitterGroup.Title + " Sound: " + soundToPlay.Title;
                        this.activeSoundState = MediaElementState.Playing;
                        soundToPlay.PlaySoundFromStart();
                    }
                }
                else
                {
                    ErrorTextBlock.Text = "Couldn't retrieve sound!" + " Twitter" + hashtag;
                }
            }
        }

        private void TwitterModeToggleSwitch_Checked(object sender, RoutedEventArgs e)
        {
            if (twitterStream != null)
            {
                this.twitterStream.StartMatchingAllConditionsAsync();
            }
        }

        private void TwitterModeToggleSwitch_Unchecked(object sender, RoutedEventArgs e)
        {
            if (twitterStream != null)
            {
                this.twitterStream.Stop();
            }
        }

        private void testTweetButton_Click(object sender, RoutedEventArgs e)
        {
            SimulateTweetIncoming();
        }

        private void SetUpTwitterSounds()
        {
            SoundGroup twitterSounds = new SoundGroup("twitterSounds", "Twitter", MAX_LONG_DISTANCE_FEET + 1.0, MAX_LONG_DISTANCE_FEET + 1.0);

            MonsterSoundsViewModel.Groups.Add(twitterSounds);

            AddSoundRemovedHandlerToGroup(twitterSounds);

            InitializeSound("Twitterboo", "boo", twitterSounds, "ms-appx:///Assets/Sounds/boohaha.wav");
            InitializeSound("Twittercackle", "cackle", twitterSounds, "ms-appx:///Assets/Sounds/cackle.wav");
            InitializeSound("TwitterCat", "Cat", twitterSounds, "ms-appx:///Assets/Sounds/catscrem.wav");
            InitializeSound("TwitterGhoul", "Ghoul", twitterSounds, "ms-appx:///Assets/Sounds/ghoullaf.wav");
            InitializeSound("TwitterGoBack", "GoBack", twitterSounds, "ms-appx:///Assets/Sounds/goback2.wav");
            InitializeSound("TwitterMoan", "Moan", twitterSounds, "ms-appx:///Assets/Sounds/gostmoan.wav");
            InitializeSound("TwitterHelloChildren", "HelloChildren", twitterSounds, "ms-appx:///Assets/Sounds/helochil.wav");
            InitializeSound("TwitterHappyHalloween", "HappyHalloween", twitterSounds, "ms-appx:///Assets/Sounds/hpyhalwn.wav");
            InitializeSound("TwitterWelcome", "Welcome", twitterSounds, "ms-appx:///Assets/Sounds/welcome.wav");

        }
    }
}

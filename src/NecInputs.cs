using PepperDash.Essentials.Core.DeviceTypeInterfaces;
using System;
using System.Collections.Generic;

namespace PDT.NecDisplay.EPI
{
    public class NecInputs : ISelectableItems<string>
    {
        private Dictionary<string, ISelectableItem> _items = new Dictionary<string, ISelectableItem>();

        public Dictionary<string, ISelectableItem> Items 
        { 
            get 
            {
                return _items;
            }
            set
            {
                if (_items == value)
                    return;

                _items = value;

                ItemsUpdated?.Invoke(this, null);
            }
        }

        private string _currentItem;

        public string CurrentItem
        {
            get
            {
                return _currentItem;
            }
            set
            {
                if (_currentItem == value)
                    return;

                _currentItem = value;

                CurrentItemChanged?.Invoke(this, null);
            }
        }

        public event EventHandler ItemsUpdated;
        public event EventHandler CurrentItemChanged;
    }

    public class NecInput : ISelectableItem
    {
        private bool _isSelected;

        private readonly PdtNecDisplay _parent;

        private string _command;

        public NecInput(string key, string name, PdtNecDisplay parent, string command)
        {
            Key = key;
            Name = name;
            _parent = parent;
            _command = command;

            if (NecInputFeedback.TryGetCommandTarget(command, out var opCode, out var value))
            {
                _opCode = opCode;
                _value = value;
            }
        }

        private readonly string _opCode;
        private readonly string _value;

        /// <summary>
        /// True when an input reply's operation code and current value are the ones this input's command sets.
        /// </summary>
        public bool MatchesReply(string opCode, string value) =>
            _opCode != null && _opCode == opCode && _value == value;

        public string Key { get; private set; }
        public string Name { get; private set; }

        public event EventHandler ItemUpdated;

        public bool IsSelected
        {
            get { return _isSelected; }
            set
            {
                if (value == _isSelected)
                    return;

                _isSelected = value;
                var handler = ItemUpdated;
                if (handler != null)
                    handler(this, EventArgs.Empty);
            }
        }

        public void Select()
        {
            _parent.AppendChecksumAndSend(_command);
            _parent.Poll();
        }
    }
}

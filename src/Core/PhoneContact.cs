using System;
using System.Reflection;

namespace SlotFour
{
    // Optional adapter. Only bind to the phone library's public contact API.
    internal sealed class PhoneContact : IDisposable
    {
        readonly object phone, book, entry;
        readonly MethodInfo update, close, remove;
        readonly EventInfo answered;
        readonly Delegate listener;
        readonly Action request;
        public PhoneContact(Assembly library,Action onCall)
        {
            request=onCall;
            Type handset=library.GetType("iFruitAddon2.CustomiFruit",true);
            Type contact=library.GetType("iFruitAddon2.iFruitContact",true);
            phone=Activator.CreateInstance(handset);
            book=handset.GetProperty("Contacts").GetValue(phone);
            entry=Activator.CreateInstance(contact,"SlotFour");
            contact.GetProperty("Active").SetValue(entry,true);
            update=handset.GetMethod("Update",Type.EmptyTypes);
            close=handset.GetMethod("Close",new[]{typeof(int)});
            remove=book.GetType().GetMethod("Remove",new[]{contact});
            if (update==null || close==null || remove==null) throw new MissingMethodException("Phone API");
            answered=contact.GetEvent("Answered");
            listener=Delegate.CreateDelegate(answered.EventHandlerType,this,GetType().GetMethod(nameof(Answer)));
            answered.AddEventHandler(entry,listener);
            book.GetType().GetMethod("Add",new[]{contact}).Invoke(book,new[]{entry});
        }
        public void Answer(object contact)
        {
            request();
            close.Invoke(phone,new object[]{750});
        }
        public void Tick()=>update.Invoke(phone,null);
        public void Dispose()
        {
            answered.RemoveEventHandler(entry,listener);
            remove.Invoke(book,new[]{entry});
        }
    }
}

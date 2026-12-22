// Runtime for the numeric subset of Kaze. Build with strict IEEE arithmetic.
#include <algorithm>
#include <exception>
#include <initializer_list>
#include <cmath>
#include <cstdio>
#include <cstdlib>
#include <functional>
#include <memory>
#include <string>
#include <vector>
using List=std::shared_ptr<std::vector<double>>;
int line=0, depth=0;
struct Frame {
    int saved=line;
    Frame(){if(++depth>250) throw "Too many nested calls.";}
    ~Frame(){--depth;if(!std::uncaught_exceptions())line=saved;}
};
double safe(double v){if(!std::isfinite(v))throw "Expected a finite number.";return v;}
double whole(double v){if(std::trunc(v)!=v||std::abs(v)>9007199254740991.)throw "Expected a whole number in range.";return v;}
double step(double v){if(v==0)throw "Range step cannot be zero.";return whole(v);}
double divide(double a,double b){if(!b)throw "Cannot divide by zero.";return safe(a/b);}
double mod(double a,double b){
    if(!b)throw "Cannot divide by zero.";
    if(a>=-2147483648. && a<=2147483647. && b>=1 && b<=2147483647. &&
       a==int(a) && b==int(b))return int(a)%int(b);
    return std::fmod(a,b);
}
bool prime(double x){
    whole(x);
    auto n=(long long)x;
    if(n<2 || n%2==0)return n==2;
    for(long long d=3;d*d<=n;d+=2)if(n%d==0)return false;
    return true;
}
List make(std::initializer_list<double> init){return std::make_shared<std::vector<double>>(init);}
const std::vector<double>& values(const List& a){
    if(!a)throw "Expected a list.";
    return *a;
}
double aggregate(const List& a,int op){
    const auto& data=values(a);
    double sum=0;
    for(double x:data)sum+=x;
    if(!op)return safe(sum);
    if(data.empty())throw "Use a nonempty list.";
    double mean=safe(sum/data.size());
    if(op==1)return mean;
    double squares=0;
    for(double x:data){double d=x-mean;squares+=d*d;}
    return safe(squares/data.size());
}
List combine(const List& a,const List& b,double scalar,int op){
    auto n=values(a).size();
    if(op!=2 && values(b).size()!=n)throw "Use vectors of equal length.";
    auto result=std::make_shared<std::vector<double>>(n);
    auto dest=result->data();
    auto x=a->data();
    if(op==2){
        for(size_t i=0;i<n;i++)dest[i]=x[i]*scalar;
    }else{
        auto y=b->data();
        if(op==0){for(size_t i=0;i<n;i++)dest[i]=x[i]+y[i];}
        else {for(size_t i=0;i<n;i++)dest[i]=x[i]-y[i];}
    }
    for(auto v:*result)safe(v);
    return result;
}
void push(const List& list,double value){
    if(!list)throw "Expected a list.";
    list->push_back(value);
}
double read(const List& a,double index){
    if(index<0 || index>=values(a).size())throw "Index outside this list.";
    return (*a)[size_t(whole(index))];
}
List range(double first,double end){
    double n=std::abs(whole(first)-whole(end))+1;
    if(n>1000000 || first<-2147483648. || first>2147483647. || end<-2147483648. || end>2147483647.)throw "Range too large.";
    auto result=std::make_shared<std::vector<double>>(size_t(n));
    for(size_t i=0;i<result->size();i++)(*result)[i]=first+(end>=first?1.:-1.)*i;
    return result;
}
void reserve(const List& a,double n){
    if(a && n>0 && n<=1000000)a->reserve(a->size()+size_t(n));
}
double textLength(const std::string& s){
    size_t count=0;
    for(unsigned char c:s)if((c&0xc0)!=0x80)++count;
    return double(count);
}
void out(const std::string& value){std::fwrite(value.data(),1,value.size(),stdout);}
void out(bool v){std::fputs(v?"true":"false",stdout);}
void out(double v){
    if(!v){std::putchar('0');return;}
    char s[64];
    std::snprintf(s,sizeof s,"%.15G",v);
    if(std::strtod(s,nullptr)!=v)std::snprintf(s,sizeof s,"%.17G",v);
    std::fputs(s,stdout);
}
void out(const List& v){
    std::putchar('[');
    for(size_t i=0;i<values(v).size();i++){if(i)std::fputs(", ",stdout);out((*v)[i]);}
    std::putchar(']');
}
std::string display(const std::string& value){return value;}
std::string display(bool v){return v?"true":"false";}
std::string display(double v){
    if(!v)return "0";
    char s[64];std::snprintf(s,sizeof s,"%.15G",v);
    if(std::strtod(s,nullptr)!=v)std::snprintf(s,sizeof s,"%.17G",v);
    return s;
}
std::string display(const List& v){
    std::string s="[";
    for(size_t i=0;i<values(v).size();i++){if(i)s+=", ";s+=display((*v)[i]);}
    return s+"]";
}
int main(){
    try {
        // PROGRAM
        return 0;
    } catch(const char* msg){std::fprintf(stderr,"Line %d - %s\n",line,msg);}
      catch(const std::exception& e){std::fprintf(stderr,"Line %d - %s\n",line,e.what());}
    return 1;
}
